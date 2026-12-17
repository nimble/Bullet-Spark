using UnityEngine;

namespace BulletSpark
{
    internal sealed class PulseHud
    {
        static readonly Color Navy = new Color(.035f,.082f,.145f,.90f);
        static readonly Color Slate = new Color(.11f,.20f,.30f,.93f);
        static readonly Color Cyan = new Color(.29f,1f,.96f);
        static readonly Color Amber = new Color(1f,.73f,.25f);
        static readonly Color Rose = new Color(1f,.25f,.37f);
        static readonly Color Pale = new Color(.78f,.88f,.94f);
        static readonly Color White = Color.white;
        readonly GUIContent text = new GUIContent();
        GUIStyle style;
        readonly Texture2D circle;
        float u;

        public PulseHud()
        {
            const int size = 128;
            circle = new Texture2D(size, size, TextureFormat.RGBA32, false);
            circle.wrapMode = TextureWrapMode.Clamp;
            for (int x=0; x<size; ++x)
            for (int y=0; y<size; ++y)
            {
                float d = new Vector2(x-63.5f, y-63.5f).magnitude;
                circle.SetPixel(x,y,new Color(1,1,1,Mathf.Clamp01(64f-d)));
            }
            circle.Apply(false,true);
        }
        public void Dispose() => Object.Destroy(circle);
        static Rect Flip(Rect r) => new Rect(r.x, Screen.height-r.yMax, r.width,r.height);

        static void Fill(Rect r, Color color)
        {
            GUI.color = color;
            GUI.DrawTexture(Flip(r), Texture2D.whiteTexture);
        }
        void Dot(Vector2 c, float radius, Color color)
        {
            float w = radius*u;
            GUI.color = color;
            GUI.DrawTexture(Flip(new Rect(c.x-w,c.y-w,w*2,w*2)),circle);
        }
        void Label(Rect r, string value, float size, Color color, bool left=false)
        {
            style.fontSize = Mathf.Max(9,Mathf.RoundToInt(size*u));
            style.alignment = left ? TextAnchor.MiddleLeft : TextAnchor.MiddleCenter;
            style.normal.textColor = color;
            text.text = value;
            GUI.color = White;
            GUI.Label(Flip(r),text,style);
        }

        public void Paint(Frame f, Phase phase, RunState run, DeckControls input, int best,
            int sensitivity, bool sound, bool fireDragLooks, float hit, float hurt, int points, float popup)
        {
            if (Event.current.type != EventType.Repaint) return;
            if (style == null)
                style = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, padding = new RectOffset(), wordWrap = false };
            u = f.Unit;
            var old = GUI.color;
            if (phase == Phase.Playing) Game(f,run,input,hit,hurt,points,popup);
            else Menu(f,phase,run,best,sensitivity,sound,input.TouchMode,fireDragLooks);
            GUI.color = old;
        }

        void Menu(Frame f, Phase phase, RunState run, int best, int sens, bool sound, bool touch, bool fireDragLooks)
        {
            float x = f.Play.x, y = f.Safe.center.y;
            Fill(new Rect(0,0,Screen.width,Screen.height),new Color(.02f,.07f,.15f,.22f));
            Fill(new Rect(0,0,x+470*u,Screen.height),Navy);
            Fill(new Rect(x+470*u,0,3*u,Screen.height),Cyan);
            Fill(new Rect(x,y+244*u,39*u,6*u),Cyan);
            Label(new Rect(x+57*u,y+229*u,380*u,38*u),"SKYLINE RELAY    /    01",23,Pale,true);
            bool result = phase == Phase.Result;
            if (result)
            {
                Label(new Rect(x,y+132*u,455*u,92*u),run.Shield<=0 ? "SIGNAL LOST" : "TIME UP",59,White,true);
                Label(new Rect(x,y+52*u,455*u,95*u),run.Score.ToString("D5"),86,Cyan,true);
                Label(new Rect(x,y-7*u,455*u,50*u),
                    run.Breaks+" DRONES   /   "+(run.Shots==0 ? 0 : 100*run.Hits/run.Shots)+"% HITS",24,White,true);
            }
            else
            {
                Label(new Rect(x,y+127*u,455*u,97*u),phase==Phase.Title ? "BULLET" : "RUN",89,White,true);
                Label(new Rect(x,y+40*u,455*u,104*u),phase==Phase.Title ? "SPARK" : "PAUSED",89,Cyan,true);
                Label(new Rect(x,y-4*u,454*u,43*u),phase==Phase.Title ?
                    "90 seconds. Break the drones." : "Your run is on hold.",25,White,true);
            }
            Label(new Rect(x,y-49*u,445*u,40*u),"PERSONAL BEST    "+best.ToString("D5"),21,Amber,true);
            Fill(f.Play,Cyan);
            Label(f.Play,result ? "RETRY   >" : phase==Phase.Title ? "START RUN   >" : "RESUME   >",32,Navy);
            Fill(f.Minus,Slate); Fill(f.Plus,Slate); Fill(f.Sound,Slate);
            Label(f.Minus,"-",38,White); Label(f.Plus,"+",35,White);
            Label(f.Sound,sound ? "SFX ON" : "SFX OFF",22,sound ? Cyan : Pale);
            Label(new Rect(f.Minus.xMax,f.Minus.y+32*u,108*u,33*u),"LOOK",16,Pale);
            Label(new Rect(f.Minus.xMax,f.Minus.y+5*u,108*u,38*u),sens.ToString()+"%",23,White);
            Fill(f.FireDrag,Slate);
            Label(new Rect(f.FireDrag.x+20*u,f.FireDrag.y,213*u,f.FireDrag.height),"FIRE DRAG",21,Pale,true);
            var dragChoice = new Rect(f.FireDrag.xMax-141*u,f.FireDrag.y+10*u,131*u,f.FireDrag.height-20*u);
            Fill(dragChoice,fireDragLooks ? Cyan : Amber);
            Label(dragChoice,fireDragLooks ? "LOOK" : "FIXED",22,Navy);
            float guide = f.Safe.width-(x-f.Safe.x)-502*u;
            Rect hint = new Rect(x+487*u,f.Safe.y+31*u,guide,66*u);
            Fill(hint,Navy);
            Label(hint,touch ? "LEFT MOVE    /    RIGHT LOOK    /    HOLD FIRE" :
                "WASD    /    MOUSE + CLICK    /    ESC",20,White);
        }

        void Game(Frame f, RunState run, DeckControls input, float hit, float hurt, int points, float popup)
        {
            float x = f.Safe.x+24*u, y = f.Safe.yMax-94*u;
            float cx = Screen.width*.5f, cy = Screen.height*.5f;
            if (hurt > 0)
            {
                var red = new Color(1,.1f,.2f,.8f*hurt);
                Fill(new Rect(0,0,Screen.width,Screen.height),new Color(1,.08f,.18f,.16f*hurt));
                Fill(new Rect(0,0,Screen.width,8*u),red);
                Fill(new Rect(0,Screen.height-8*u,Screen.width,8*u),red);
            }
            Fill(new Rect(x,y,303*u,77*u),Navy);
            Fill(new Rect(x,y,5*u,77*u),Cyan);
            Label(new Rect(x+18*u,y+40*u,155*u,32*u),"SCORE",18,Pale,true);
            Label(new Rect(x+18*u,y+2*u,151*u,45*u),run.Score.ToString("D5"),36,White,true);
            Label(new Rect(x+155*u,y+11*u,133*u,55*u),"x"+Mathf.Max(1,run.Chain)+" CHAIN",21,Amber);
            Fill(new Rect(x+155*u,y+7*u,133*u*run.ChainTime/RunState.ChainWindow,5*u),Amber);
            int seconds = Mathf.CeilToInt(run.Remaining);
            var clock = new Rect(f.Safe.center.x-81*u,y,162*u,77*u);
            Fill(clock,Navy);
            Label(clock,(seconds/60).ToString("00")+":"+(seconds%60).ToString("00"),39,seconds<=10 ? Rose : White);
            Fill(f.Pause,Navy); Label(f.Pause,"II",34,White);

            Dot(new Vector2(cx,cy),4,Navy);
            Dot(new Vector2(cx,cy),2.7f,White);
            for (int dir=-1; dir<=1; dir+=2)
            {
                Color c = hit>0 ? Amber : White;
                float gap = (hit>0 ? 18 : 14)*u*dir;
                Fill(new Rect(cx+gap-5*u,cy-1.5f*u,10*u,3*u),c);
                Fill(new Rect(cx-1.5f*u,cy+gap-5*u,3*u,10*u),c);
            }
            if (popup>0)
                Label(new Rect(cx-94*u,cy+(40+30*(1-popup))*u,188*u,49*u),"+"+points,32,Amber);
            if (run.Depleted)
                Label(new Rect(cx-117*u,cy-90*u,234*u,48*u),"RECHARGING",22,Amber);
            float bx = f.Safe.center.x-206*u, by = f.Safe.y+20*u;
            Fill(new Rect(bx,by,412*u,90*u),Navy);
            Meter("SHIELD",run.Shield,bx+14*u,by+46*u,run.Shield<=30 ? Rose : Cyan);
            Meter("CHARGE",run.Charge,bx+14*u,by+9*u,Amber);

            if (input.TouchMode)
            {
                var anchor = input.MovingStick ? input.Anchor : f.Stick;
                var outline = new Color(.86f,.97f,1f,.46f);
                var inside = new Color(.04f,.12f,.2f,.55f);
                Dot(anchor,93,outline); Dot(anchor,89,inside);
                Dot(anchor + input.Movement*(66*u),32,outline);
                Dot(f.Fire,94,input.Firing ? Amber : Cyan); Dot(f.Fire,89,inside);
                Label(new Rect(f.Fire.x-85*u,f.Fire.y-40*u,170*u,80*u),"FIRE",31,White);
            }
            else
            {
                var hint = new Rect(f.Safe.xMax-200*u,by,176*u,50*u);
                Fill(hint,Navy); Label(hint,"ESC   PAUSE",20,Pale);
            }
        }

        void Meter(string label, float value, float x, float y, Color tint)
        {
            Label(new Rect(x,y,103*u,35*u),label,20,Pale,true);
            Label(new Rect(x+326*u,y,62*u,35*u),Mathf.CeilToInt(value).ToString(),23,White);
            Fill(new Rect(x+108*u,y+12*u,209*u,12*u),Slate);
            Fill(new Rect(x+108*u,y+12*u,209*u*value*.01f,12*u),tint);
        }
    }
}
