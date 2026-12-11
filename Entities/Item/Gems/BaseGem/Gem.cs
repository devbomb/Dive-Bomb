using Godot;
using System.Linq;

namespace FastDragon
{
    public partial class Gem : Node3D
    {
        public const float HomeInOnRevealRadius = 2f;
        public const float HomingDuration = 0.5f;
        public const float FloorSnapDistance = 3;
        public const float RevealJumpVelocity = 10;
        public const float Gravity = 30;

        public bool IsCollectedInSaveFile => this.GetLevel()
            ?.GetProgress()
            ?.IsGemCollected(Value, SaveKey) ?? false;

        [Export] public GemColor Value;

        public bool StartHidden = false;

        public string SaveKey => _saveKeyGen.SaveKey;

        public bool CanReveal => _currentState.CanReveal;
        public bool CanEnqueue => _currentState.CanEnqueue;
        public bool CanCollect => _currentState.CanCollect;
        public bool CanBePointedTo => _currentState.CanBePointedTo;
        private GemState _currentState => _stateMachine.CurrentState as GemState;

        public Area3D CollectionArea => GetNode<Area3D>("%CollectionArea");

        private RayCast3D _raycast => GetNode<RayCast3D>("%RayCast3D");

        private AnimationPlayer _sparkleAnim => GetNode<AnimationPlayer>("%SparkleAnimator");

        private AudioStreamPlayer _homeInSound => GetNode<AudioStreamPlayer>("%HomeInSound");
        private AudioStreamPlayer _collectSound => GetNode<AudioStreamPlayer>("%CollectSound");

        private Node3D _modelPoint => GetNode<Node3D>("%ModelPoint");

        // Need to actually store this node instead of using a getter, since
        // we temporarily remove it from the scene tree.  If the getter were
        // called during a temporary removal, it would result in a
        // NullReferenceException.
        private VisibleOnScreenEnabler3D _visibleEnabler;
        private Node _visibleEnablerParent;

        private Transform3D _initialPos;

        private readonly StateMachine _stateMachine = new();
        private readonly SaveKeyGenerator _saveKeyGen = new();

        public Gem()
        {
            AddChild(_stateMachine);
            AddChild(_saveKeyGen);
        }

        public override void _Ready()
        {
            base._Ready();

            // Add a random offset to the spinning animation.
            // The animation is implemented in a shader for performance, since
            // there are tons of gems in every level.
            foreach (var meshInstance in _modelPoint.EnumerateDescendantsOfType<MeshInstance3D>())
            {
                meshInstance.SetInstanceShaderParameter("time_offset", GD.Randf() * 3f);
            }

            _visibleEnabler = GetNode<VisibleOnScreenEnabler3D>("%VisibleEnabler");
            _visibleEnablerParent = _visibleEnabler.GetParent();

            _initialPos = GlobalTransform;
            Reset();

            SignalBus.Instance.LevelReset += Reset;
        }

        public void Reset()
        {
            GlobalTransform = _initialPos;
            this.ResetPhysicsInterpolation3D();

            if (IsCollectedInSaveFile)
                ChangeState<Collected>();
            else if (StartHidden)
                ChangeState<Unrevealed>();
            else
                ChangeState<Revealed>();
        }

        public void OnCollectionAreaBodyEntered(Node3D body)
        {
            if (body is Player && CanCollect)
                StartHomingIn();
        }

        /// <summary>
        /// Reveals the gem, if it isn't already collected.
        /// </summary>
        public void Reveal()
        {
            if (!CanReveal)
                return;

            // If the player is close enough, automatically home in on them.
            var player = GetTree().FindNode<Player>();
            if (player.GlobalPosition.DistanceTo(GlobalPosition) < HomeInOnRevealRadius)
            {
                StartHomingIn();
                return;
            }

            ChangeState<Revealing>();
        }

        public void StartHomingIn()
        {
            ChangeState<Homing>();
        }

        public void Collect()
        {
            var level = this.GetLevel();
            if (level != null)
            {
                level.GetProgress().CollectGem(Value, SaveKey);

                if (!this.IsTimeTrialMode())
                    SaveFileManager.Current.CurrentLevelVisit.AddToGemsFound(Value);
            }

            SignalBus.Instance.EmitItemCollected();
            _collectSound.Play();
            ChangeState<Collected>();

            SaveFileManager.Instance.RequestAutosave();
        }

        public void Sparkle()
        {
            _sparkleAnim.Play("Sparkle");
        }

        private void ChangeState<TState>() where TState : GemState, new()
        {
            _stateMachine.ChangeState<TState>();
        }

        private Node3D GetPlayer()
        {
            var player = GetTree().Root
                .EnumerateDescendants()
                .First(n => n is Player);

            return (Node3D)player;
        }

        private void EnableVisibilityEnabler()
        {
            if (!_visibleEnabler.IsInsideTree())
                _visibleEnablerParent.AddChild(_visibleEnabler);
        }

        private void DisableVisibilityEnabler()
        {
            if (_visibleEnabler.IsInsideTree())
            {
                _visibleEnablerParent.RemoveChild(_visibleEnabler);
                ProcessMode = ProcessModeEnum.Inherit;
            }
        }

        private abstract class GemState : State<Gem>
        {
            public virtual bool CanReveal => false;
            public virtual bool CanEnqueue => false;
            public virtual bool CanCollect => false;
            public virtual bool CanBePointedTo => false;
        }

        private class Unrevealed : GemState
        {
            public override bool CanReveal => true;
            public override bool CanBePointedTo => true;

            public override void OnStateEntered()
            {
                Self.Visible = false;
            }

            public override void OnStateExited()
            {
                Self.Visible = true;
            }
        }

        private class Collected : GemState
        {
            public override void OnStateEntered()
            {
                Self.Visible = false;
            }

            public override void OnStateExited()
            {
                Self.Visible = true;
            }
        }

        private class Revealing : GemState
        {
            public override bool CanBePointedTo => true;
            public override bool CanCollect => true;

            private Vector3 _velocity;

            public override void OnStateEntered()
            {
                _velocity = Vector3.Up * RevealJumpVelocity;
            }

            public override void _PhysicsProcess(double deltaD)
            {
                float delta = (float)deltaD;

                _velocity += Vector3.Down * Gravity * delta;

                // Don't do any collision checking if we're still moving upward.
                // That way, the "pop up" won't be skipped if the gem starts out
                // already on the floor.
                if (_velocity.Y > 0)
                {
                    Self.GlobalPosition += _velocity * delta;
                    return;
                }

                var collider = MoveAndCollide(_velocity * delta);
                if (collider != null)
                {
                    _velocity = Vector3.Zero;

                    if (collider is StaticBody3D)
                        ChangeState<Revealed>();
                }
            }

            private GodotObject MoveAndCollide(Vector3 motion)
            {
                Self._raycast.TargetPosition = motion;
                Self._raycast.ForceRaycastUpdate();

                Self.GlobalPosition = Self._raycast.IsColliding()
                    ? Self._raycast.GetCollisionPoint()
                    : Self.GlobalPosition + motion;

                return Self._raycast.GetCollider();
            }
        }

        private class Revealed : GemState
        {
            public override bool CanEnqueue => true;
            public override bool CanBePointedTo => true;
            public override bool CanCollect => true;

            public override void OnStateEntered()
            {
                // Snap to the floor when first loading in, to allow for
                // level designer laziness.
                Self._raycast.TargetPosition = Vector3.Down * FloorSnapDistance;
                Self._raycast.ForceRaycastUpdate();

                if (Self._raycast.IsColliding())
                    Self.GlobalPosition = Self._raycast.GetCollisionPoint();
            }
        }

        private class Homing : GemState
        {
            private Vector3 _homingStartPos;
            private float _homingTimer;

            public override void OnStateEntered()
            {
                _homingStartPos = Self.GlobalPosition;
                _homingTimer = 0;
                Self._homeInSound.Play();

                // HACK: Don't let the gem fall asleep when going off-screen,
                // so the player doesn't get screwed over for moving too fast.
                // Do this by temporarily removing the visibility detector while
                // in this state.
                Self.DisableVisibilityEnabler();
            }

            public override void OnStateExited()
            {
                Self.EnableVisibilityEnabler();
            }

            public override void _PhysicsProcess(double deltaD)
            {
                float delta = (float)deltaD;

                _homingTimer += delta;
                float t = _homingTimer / HomingDuration;
                t = FastSlowFast(t, 1.4f);

                Vector3 start = _homingStartPos;
                Vector3 end = Self.GetPlayer().GlobalPosition + (Vector3.Up * 0.25f);
                Vector3 control = GetTree().Root.GetCamera3D().GlobalPosition + (Vector3.Up * 3);

                Self.GlobalPosition = start.LerpBezier(end, control, t);

                Vector3 forward = (Self.GlobalPosition - control).Normalized();
                Vector3 targetRot = forward.ForwardToEulerAnglesRad();

                float decayRate = 5f;
                Self.GlobalRotation = new Vector3(
                    AngleMath.DecayToward(Self.GlobalRotation.X, targetRot.X, decayRate, delta),
                    AngleMath.DecayToward(Self.GlobalRotation.Y, targetRot.Y, decayRate, delta),
                    AngleMath.DecayToward(Self.GlobalRotation.Z, targetRot.Z, decayRate, delta)
                );

                if (_homingTimer >= HomingDuration)
                {
                    Self.Collect();
                }
            }

            private float FastSlowFast(float t, float exponent)
            {
                t = (2 * t) - 1;
                float c = Mathf.Sign(t) * Mathf.Pow(Mathf.Abs(t), exponent);
                return (c + 1) / 2;
            }
        }
    }
}