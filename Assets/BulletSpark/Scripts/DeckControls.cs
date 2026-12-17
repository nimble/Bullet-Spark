using UnityEngine;
using UnityEngine.InputSystem;
using FingerTouch = UnityEngine.InputSystem.EnhancedTouch.Touch;

namespace BulletSpark
{
    internal enum Phase { Title, Playing, Paused, Result }
    internal enum Command { None, Play, Pause, Sound, Slower, Faster, FireDrag }

    // Pixels, bottom left origin. Both input and drawing use the same safe frame.
    internal readonly struct Frame
    {
        public readonly Rect Safe, Pause, Play, Minus, Plus, Sound, FireDrag;
        public readonly float Unit;
        public readonly Vector2 Stick, Fire;
        public Frame(Rect safe)
        {
            Safe = safe;
            float u = Unit = Mathf.Min(safe.width/1080f, safe.height/650f);
            Stick = new Vector2(safe.xMin + u*138, safe.yMin + u*139);
            Fire = new Vector2(safe.xMax - u*143, safe.yMin + u*138);
            Pause = new Rect(safe.xMax - 110*u, safe.yMax - 102*u, 94*u, 88*u);
            float x = safe.xMin + 70*u, y = safe.center.y;
            Play = new Rect(x,y-148*u,414*u,84*u);
            Minus = new Rect(x,y-226*u,77*u,66*u);
            Plus = new Rect(x+185*u,y-226*u,77*u,66*u);
            Sound = new Rect(x+277*u,y-226*u,137*u,66*u);
            FireDrag = new Rect(x,y-311*u,414*u,70*u);
        }
        public bool InFire(Vector2 p) => (Fire-p).sqrMagnitude <= 94*94*Unit*Unit;
        public Command Tap(Vector2 p)
        {
            if (Play.Contains(p)) return Command.Play;
            if (Minus.Contains(p)) return Command.Slower;
            if (Plus.Contains(p)) return Command.Faster;
            if (Sound.Contains(p)) return Command.Sound;
            if (FireDrag.Contains(p)) return Command.FireDrag;
            return Command.None;
        }
    }

    internal sealed class DeckControls
    {
        public Vector2 Movement { get; private set; }
        public Vector2 Look { get; private set; }
        public bool Firing { get; private set; }
        public bool TouchMode { get; private set; } = Application.isMobilePlatform;
        public bool MovingStick => moveId != -1;
        public Vector2 Anchor { get; private set; }
        int moveId = -1, lookId = -1, fireId = -1;
        bool ignoreDelta;

        public void Release()
        {
            moveId = lookId = fireId = -1;
            Firing = false;
            ignoreDelta = true;
            Movement = Look = Vector2.zero;
        }

        public Command Read(Frame frame, bool playing, bool fireDragLooks = true)
        {
            Movement = Look = Vector2.zero;
            Firing = false;
            var keyboard = Keyboard.current;
            var mouse = Mouse.current;
            if (keyboard != null)
            {
                if (playing && keyboard.escapeKey.wasPressedThisFrame) return Command.Pause;
                if (!playing && (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame))
                    return Command.Play;
                if (playing)
                {
                    float x = (keyboard.dKey.isPressed ? 1 : 0) - (keyboard.aKey.isPressed ? 1 : 0);
                    float y = (keyboard.wKey.isPressed ? 1 : 0) - (keyboard.sKey.isPressed ? 1 : 0);
                    Movement = Vector2.ClampMagnitude(new Vector2(x,y), 1);
                }
            }

            bool moving = false, looking = false, firing = false, touched = false;
            // Clear ended owners first: one thumb can lift and land on the same frame.
            foreach (var touch in FingerTouch.activeTouches)
            {
                if (!touch.inProgress || touch.began) continue;
                moving |= touch.touchId == moveId;
                looking |= touch.touchId == lookId;
                firing |= touch.touchId == fireId;
            }
            if (!moving) moveId = -1;
            if (!looking) lookId = -1;
            if (!firing) fireId = -1;
            foreach (var touch in FingerTouch.activeTouches)
            {
                bool began = touch.began;
                if (!touch.inProgress) continue;
                touched = TouchMode = true;
                Vector2 p = touch.screenPosition;
                if (!playing)
                {
                    if (began) return frame.Tap(p);
                    continue;
                }
                int id = touch.touchId;
                if (began)
                {
                    if (frame.Pause.Contains(p)) return Command.Pause;
                    if (frame.InFire(p) && fireId < 0) fireId = id;
                    else if (p.x < frame.Safe.center.x && moveId < 0)
                    {
                        moveId = id;
                        Anchor = p;
                    }
                    else if (p.x >= frame.Safe.center.x && lookId < 0) lookId = id;
                }
                if (id == moveId)
                {
                    Movement = Vector2.ClampMagnitude((p - Anchor)/(frame.Unit*72), 1);
                }
                bool ownsFire = id == fireId;
                if (ownsFire) Firing = true;
                // Fixed filters only the FIRE finger. A separate look touch still steers.
                if (!began && (id == lookId || (ownsFire && fireDragLooks)))
                    Look += touch.delta * (.165f/frame.Unit);
            }
            if (!touched && mouse != null)
            {
                if (mouse.leftButton.wasPressedThisFrame) TouchMode = false;
                if (!playing && mouse.leftButton.wasPressedThisFrame)
                    return frame.Tap(mouse.position.ReadValue());
                if (playing)
                {
                    Firing = mouse.leftButton.isPressed || mouse.leftButton.wasPressedThisFrame;
                    if (!ignoreDelta) Look = mouse.delta.ReadValue() * .11f;
                }
            }
            ignoreDelta = false;
            return Command.None;
        }
    }
}
