using System;

// Playback helper from the dog motion pack (art/dog-motion/DogMotion.cs), unchanged apart from the namespace.
namespace BAIby.Character
{
    // Frame numbers are zero-based. The floor origin is (170,213) in a top-down cell.
    // Offsets here are in source pixels, positive Y up. Mirror everything for a left start.
    internal static class DogMotion
    {
        public enum Kind { Walk, Fetch, Shake, Paw, Sniff, Scratch, Chew, Greet,
                           Butterfly, Roll, Beg, Nap, Howl, Wash, Play, Zoomies }
        public enum Item { None, Ball, Open, Folded, Bassinet }
        public struct Pose {
            public int Frame;
            public bool Left, Finished;
            public float X, Y, TiltDegrees, Height;
            public Item Prop;
            public float PropX, PropY, PropWidth;
        }
        static readonly float[] Times = {4.6f,4.8f,3,3,4.8f,3.6f,4,3.4f,4.8f,3.6f,3,5.8f,3.6f,3.8f,3.2f,3.8f};
        public static float Duration(Kind kind) => Times[(int)kind];
        static float Unit(float t) => Math.Max(0, Math.Min(1,t));
        static float Ease(float t) { t=Unit(t); return t*t*(3-2*t); }
        static float Sin(float a) => (float)Math.Sin(a);
        static float Arch(float t) => 4*t*(1-t);

        // Use distance travelled for continuous walking in the room. Pass the cumulative
        // unsigned distance in unscaled artwork pixels. The host controls direction.
        public static int WalkFrame(float distance, bool young)
        {
            return (int)(Math.Abs(distance)/(young?16f:21f)%4);
        }

        static void Run(ref Pose p, float from, float to, float t, bool young, bool ball=false)
        {
            t=Unit(t);
            p.Left=to<from;
            p.X=from+(to-from)*t;
            float phase=t*(young?4:3)%1;
            p.Frame=(ball?17:8)+(phase<.54f?0:1);
            p.Y=(young?8:11)*Arch(phase);
        }

        public static Pose Sample(Kind kind, float seconds, bool young, int sniffEdge, int sleepEdge)
        {
            if(float.IsNaN(seconds)||float.IsInfinity(seconds))throw new ArgumentOutOfRangeException(nameof(seconds));
            float end=Duration(kind), t=Unit(seconds/end)*end, s=young?.77f:1;
            var p=new Pose {Frame=4,Height=1,Finished=seconds>=end};
            switch(kind){
                case Kind.Walk:
                    p.X=-135+270*Unit((t-.25f)/2.18f);
                    if(t>=.25f&&t<2.43f)p.Frame=WalkFrame(p.X+135,young);
                    if(t>=2.7f)p.Frame=t<3.11f?7:t<3.68f?12:13;
                    break;
                case Kind.Fetch:
                    p.X=-125;
                    if(t<1.98f){
                        float u=Unit((t-.22f)/1.15f);
                        p.Prop=Item.Ball;
                        p.PropWidth=31*s;
                        p.PropX=-258+(258+88+sniffEdge-170-12*s)*u;
                        p.PropY=u<.7f?110*(1-u/.7f)+92*Arch(u/.7f):39*Arch((u-.7f)/.3f);
                        p.Frame=t<.35f?4:6;
                        if(t>=.75f)Run(ref p,-125,88,(t-.75f)/.91f,young);
                        if(t>=1.66f)p.Frame=5;
                    }else if(t<2.58f){
                        p.X=88;
                        p.Frame=t<2.29f?16:19;
                    }else if(t<3.55f)Run(ref p,88,-125,(t-2.58f)/.97f,young,true);
                    else {p.Frame=t<3.84f?16:19;p.Left=t<3.84f;}
                    break;
                case Kind.Shake:
                    p.Frame=t<.4f?4:t<1.78f?30+(int)((t-.4f)*8)%2:t<2.19f?4:7;
                    break;
                case Kind.Paw:
                    p.Frame=t<.28f?4:t<.85f||t>2.48f?7:11;
                    if(p.Frame==11)p.Height=1+.018f*Sin(11*(t-.85f));
                    break;
                case Kind.Sniff:
                    float d=0;
                    for(int i=0;i<3;i++){
                        float u=Unit((t-i*1.48f)/.71f);
                        d+=u*78;
                        if(u>0&&u<1)p.Frame=WalkFrame(d,young);
                    }
                    p.X=-117+d;
                    if(p.Frame==4&&t>.25f&&t<4.45f){p.Frame=5;p.Height=1+.023f*Sin(19*t);}
                    break;
                case Kind.Scratch:
                    p.Frame=t<.52f||t>2.96f||t>1.5f&&t<1.87f?7:15+(int)(t*7)%2*11;
                    break;
                case Kind.Chew:
                    p.Frame=t<.38f||t>3.43f?28:28+(int)(t*4.7f)%2;
                    break;
                case Kind.Greet:
                    p.Frame=t<.29f?4:t<.72f?20:t<1.47f?21:t<2.21f?22:t<2.78f?21:20;
                    break;
                case Kind.Butterfly:
                    p.X=-80+87*Ease((t-1.55f)/.88f);
                    p.Prop=(int)(t*12)%2==0?Item.Open:Item.Folded;
                    p.PropWidth=p.Prop==Item.Open?45:30;
                    p.PropX=37+164*Ease(t/3.7f)+17*Sin(3*t);
                    p.PropY=172+41*Sin(t*2.5f)+7*Sin(14*t);
                    p.Frame=t<.72f?7:t<1.55f?6:t<2.43f?10:t<3.09f?4:7;
                    if(p.Frame==10)p.Y=59*s*Arch(Unit((t-1.55f)/.88f));
                    break;
                case Kind.Roll:
                    p.Frame=t<.45f||t>2.85f?12:t<.78f||t>2.52f?13:14;
                    if(p.Frame==14)p.TiltDegrees=6*Sin((t-.78f)*12);
                    break;
                case Kind.Beg:
                    p.Frame=t<.55f||t>2.54f?20:23;
                    if(p.Frame==23)p.Height=1+.025f*Sin(9*t);
                    break;
                case Kind.Nap:
                    p.Prop=Item.Bassinet;p.PropWidth=244;p.PropX=166;
                    p.X=14-(sleepEdge-170);
                    p.Frame=t<.53f?7:t<1.55f?24:t<2?7:t<2.59f?12:13;
                    break;
                case Kind.Howl:
                    p.Frame=t<.6f||t>2.95f?7:t<.81f||t>2.76f?24:27;
                    if(p.Frame==27)p.Height=1+.017f*Sin(15*t);
                    break;
                case Kind.Wash:
                    p.Frame=t<.45f||t>3.2f?7:t>1.5f&&t<1.93f?11:25;
                    if(p.Frame==25)p.Height=1+.027f*Sin(15*t);
                    break;
                case Kind.Play:
                    p.Frame=t<.36f||t>2.6f?4:t<1.21f||t>1.87f?6:10;
                    p.X=-60+120*Unit((t-1.21f)/.66f);
                    if(p.Frame==10)p.Y=43*s*Arch(Unit((t-1.21f)/.66f));
                    break;
                case Kind.Zoomies:
                    if(t<.32f){p.Frame=6;p.X=-132;}
                    else if(t<1.12f)Run(ref p,-132,132,(t-.32f)/.8f,young);
                    else if(t<1.34f){p.X=132;p.Frame=6;p.Left=true;}
                    else if(t<2.14f)Run(ref p,132,-132,(t-1.34f)/.8f,young);
                    else if(t<2.36f){p.X=-132;p.Frame=6;}
                    else if(t<3.16f)Run(ref p,-132,132,(t-2.36f)/.8f,young);
                    else {p.X=132;p.Frame=12;}
                    break;
            }
            if(p.Frame==13)p.Height=1+.018f*Sin(3*t);
            return p;
        }
    }
}
