# Unreleased
## Save files
* **Breaking:** Changed a few story flags to use a new "checkpointable" story
    flag type.  This new type of flag automatically becomes unset when you die,
    _unless_ you've reached a checkpoint since it was set.  This renders old
    save files incompatible.

## Determinism
* **Fixed:** Whenever the game needs to wait for an animation to finish, it will
    now do so by counting the number of "ticks" that have occurred since it
    started, instead of directly asking the animation player if it's done.
    * **A word on determinism**: It is common for modern games to behave
        slightly differently depending on your framerate.  EG: jumping
        2 centimeters higher at 60 fps than at 30 fps.  That's fine for most
        games, because the differences are usually unnoticeably small.
        Dive Bomb, however, is built to be speedran.  If those 2 extra
        centimeters let you barely clear an otherwise-impossible jump, then 30
        fps players are put at a severe disadvantage.  For that reason, I've
        gone to _great lengths_ to ensure Dive Bomb always behaves exactly the
        same for all players, regardless of their framerate.  Anything else
        would be unfair to players with weaker hardware.

        In general, Dive Bomb ensures determinism by advancing all of its logic
        every _tick_ instead of every _frame_.  Ticks are always exactly 1/60th
        of a second apart, regardless of your framerate.  At 30 fps, there are
        2 ticks per frame.  At 60 fps, there's 1 tick per frame.  At 120 fps,
        there is 1 tick every other frame(with linear interpolation to ensure
        it still looks smooth).  And if you have a _weird_ framerate, like 41 fps,
        then there will be 1 tick on some frames and 2 ticks on others.

        Animation players, however, exist completely outside this "tick" system.
        Every frame, they measure how much time passed since the last frame, and
        then skip the animation forward by that amount.  Before this patch, Dive
        Bomb would ask the animation player every _tick_ if its current animation
        was finished yet.  But since animations complete on _frames_, they would
        sometimes finish _barely_ too late to end on the tick they usually end
        on, meaning they would randomly take 1 more tick than usual on some
        framerates.  Or, to put it another way:
        [imagine a bus.](https://knowyourmeme.com/memes/imagine-a-bus-stop).
        Sorry, I had to.

        As of this patch, the game no longer asks the animation player if it's
        done yet.  Instead, it asks how long the animation is supposed to be
        (in seconds), divides that number by 60, and then rounds up.  It then
        waits exactly that number of ticks.  This won't always perfectly line up
        with the exact end of the animation, but that's OK.  The important part
        is that it will always wait the same number of ticks, regardless of your
        framerate.

## Movement
* **Changed:** Rolling now has a very short 0.2 second cooldown before you can
    roll again.  This cooldown can be bypassed by cancelling your roll with a
    jump.
    * **Personal note:** This is intended to nerf roll-spamming, to ensure it's
        always noticeably slower than the jump => dive => roll combo.
        It was already _slightly_ slower, but it was still fast enough that it
        was competing too well with jump => dive => roll.

* **Changed:** You no longer lose your horizontal speed or change direction when
    rubbing up against a wall while in a jumping state.

* **Changed:** You no longer lose your speed or change direction when grazing
    against a wall(without bonking) while rolling.

* **Changed:** Capped the horizontal speed loss caused by grazing against a wall
    (without bonking) while diving.  You'll still lose _some_, but nowhere near
    as much as before.

* **Fixed:** Fixed the player failing to enter the wall sliding state when
    touching a wall if the left stick is neutral.  This should make it slightly
    easier to wall jump.


## Misc
* **Changed:** Updated to Godot 4.8.  You shouldn't notice anything from this,
    but it lets me do cool new things in the future!

* **Changed:** When detecting the player, enemies now require line-of-sight to
    the player's _center_, instead of to the player's _feet_.

* **Fixed:** Fixed a camera "twitch" that would occur during the time trial
    results sequence.


# [0.0.4]
## Save files
* **Breaking:** Changed the way levels are identified in save files.  This means
    all save files from previous versions of the game are now incompatible and
    cannot be loaded.
    * **Personal note:** The game is still in alpha, so you can expect further
        compatibility-breaking updates in the future.  This isn't much of a loss
        right now, since the game is so short that losing your save isn't a big
        deal.  When the game starts getting longer (and starts reaching more
        people), I'll start looking into ways to automatically update/migrate
        save files from old versions.  For now, though, don't get too attached
        to your 20 minutes of progress ;D

* **Changed:** Save files now have a "format version" number embedded in them,
    so the game can tell if a save file is compatible with the current version
    of the game.

* **Fixed:** If an incompatible or corrupted save file exists, it will no longer
    completely destroy the save management menu.  It will instead label that
    save as either "incompatible" or "toast", and give you the opportunity to
    delete it.

## Camera
* **Changed:** You no longer need to hold down the middle mouse button to use
    mouselook.  It's just always on now, like you'd expect from any other PC
    game.

* **Changed:** The game now captures and hides your mouse cursor while the game
    is unpaused, to support the aforementioned always-on mouselook.

* **Changed:** The camera will no longer rotate on its own as you walk if you
    moved it using the mouse recently.
    * More specifically: moving the mouse now puts the camera into "mouse mode",
        during which all auto-rotation is disabled.  Mouse mode lasts until the
        next time you touch the right analog stick or press the "recenter"
        button.

* **Changed:** "Camera suggestion zones" will no longer activate if the camera
    is in "mouse mode".

* **Changed:** Drastically reduced the base mouse sensitivity.

* **Fixed:** Fixed the camera behaving strangely if you rotate it while rolling.

* **Fixed:** Fixed the player being unable to use the mouse to override
    "suggested" camera angles.
    [(issue)](https://github.com/devbomb/Dive-Bomb/issues/6)

* **Fixed:** Fixed camera controls being unintentionally enabled during the
    "parachute" cutscene at the beginning of every level.

## Snapjaw Swamp
* **Changed:** Added a tiny little "safety wall" in front of a pit on one of the
    tree branches.  This was necessary because the default camera angle makes
    that pit nearly impossible to see.

* **Changed:** The "cylinder" camera zone around one of the trees (the one that
    puts your camera into a pseudo-sidescrolling perspective) is now considered
    a "suggested" camera angle, rather than a forced one.  This means you can
    override it by using the mouse or right analog stick.

## Misc
* **Changed:** Completely refactored the collision layers for various objects.
    This should make it easier for me to decide which collision layer any
    particular object should go in.
    * Note: This _shouldn't_ have had any noticable effect on the game from a
        player's perspective, but there's a nonzero chance that I've messed
        something up in the process.  If something seems broken, you can report
        any bugs you find on the itch.io page, the discord server, or the github
        issues page.


# [0.0.3]
* **Fixed:** Fixed music not playing in time trial mode
    [(issue)](https://github.com/devbomb/Dive-Bomb/issues/1)

* **Fixed:** Fixed the wrong music playing when loading a save file during
    the tutorial's escape sequence
    [(issue)](https://github.com/devbomb/Dive-Bomb/issues/2)

* **Fixed:** Fixed the door being incorrectly locked behind you when loading a
    save file during the tutorial's escape sequence
    [(issue)](https://github.com/devbomb/Dive-Bomb/issues/3)

* **Fixed:** Fixed the player not moving with conveyor belts while they recover
    from a bonk
    [(issue)](https://github.com/devbomb/Dive-Bomb/issues/4)

* **Fixed:** Fixed the Atlas showing levels you haven't visited yet, if you open
    it from a hub world
    [(issue)](https://github.com/devbomb/Dive-Bomb/issues/5)


# [0.0.2]
* **Added:** A change log.  Wow!

* **Added:** Bonking now leaves behind an imprint of Special Agent D's face at
    the exact point of the collision.  Now you'll know exactly how close you
    were to making it up that ledge.

* **Changed:** Under-the-hood changes for how textures and materials are applied
    to level geometry when importing level files.  We now use FuncGodot's
    built-in functionality for replacing textures with materials, instead of our
    own custom solution.  You shouldn't notice any difference.

* **Changed:** It is now possible to perform a "bound jump"(this game's term for
    what Mario 64 calls a "double jump") from a standstill.  You previously
    needed to have a tiny amount of horizontal speed for it to trigger, which
    made some tricks unnecessarily difficult to set up.

* **Fixed:** Fixed the player bonking against breakable objects(such as vases)
    in very rare circumstances.  Hopefully.

* **Fixed:** Rolling off of a conveyor belt and onto stationary ground no longer
    causes you to bonk against the air.

* **Fixed:** Fixed the player incorrectly gaining small amounts of horizontal
    speed when jumping and landing, even if you weren't touching the stick.

* **Fixed:** Fixed the player being able to gain infinite height by wall jumping
    off of a wall after jumping off of a conveyor belt moving towards that wall.
    * This was happening because the player still kept the momentum from the
    conveyor belt even after jumping off of the wall, meaning your jump didn't
    take you as far away from the wall as it was supposed to.  This meant you
    could get back to the wall to jump again much quicker, allowing you to gain
    more height than you lost.

    * **Personal note**: I debated a lot about whether I should fix this or not.
        This is a game about speedrunning, and speedrunners _love_ this kind of
        bug!  What kind of signal would I be sending by fixing it?

        Ultimately, though, I decided that it was too easy to pull off for how
        potentially powerful it can be.  I'll try to think of ways I can
        reintroduce a nerfed version of this trick as an intended feature, but
        in the meantime, it had to go.

* **Fixed:** Fixed a texture in the tutorial level that was missing its normal
    map.  It should now look shinier and less flat.

* **Fixed:** Fixed the wrong background music playing if you die or reload a
    checkpoint during the tutorial level's escape sequence.

# [0.0.1] - Open Source release
This was the first verison of the game that was made public.
As such, there is no "previous" version to compare to.