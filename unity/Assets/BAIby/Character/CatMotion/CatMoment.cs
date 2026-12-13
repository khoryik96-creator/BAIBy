using System;

// Playback helper from the cat motion collection (art/cat-motion/CatMoment.cs), unchanged apart from the namespace.
namespace BAIby.Character
{
    // One-shot cat actions. Offsets are source pixels from a floor anchor, positive Y up.
    // Mirror the entire scene about its origin to reverse the initial facing direction.
    internal static class CatMoment
    {
        public enum Kind { Pounce, Roll, Knead, TailChase, Rub, Zoomies, Butterfly, Curl }
        public enum Item { None, Mouse, Quilt, Stool, Open, Folded, Bassinet }
        public struct Pose
        {
            public int Frame;
            public bool Left;
            public float X, Y, TiltDegrees, Height;
            public Item Prop;
            public float PropX, PropY, PropWidth;
            public bool Finished;
        }
        static readonly float[] Times = {3.6f,3.6f,4.8f,3.8f,3.6f,3.8f,5.2f,5.8f};
        public static float Duration(Kind kind) => Times[(int)kind];
        static float Ease(float x) { x = Math.Max(0, Math.Min(1, x)); return x*x*(3-2*x); }
        static float Sin(float radians) => (float)Math.Sin(radians);
        static float Cos(float radians) => (float)Math.Cos(radians);

        // Measurements are taken from the actual selected sheet, including kitten scaling.
        public static Pose Sample(Kind kind, float t, bool young, int landingX, int cheekX, int curlEdge)
        {
            if (float.IsNaN(t) || float.IsInfinity(t)) throw new ArgumentOutOfRangeException(nameof(t));
            float end = Duration(kind);
            t = Math.Max(0, Math.Min(t, end));
            float scale = young ? .76f : 1f;
            var p = new Pose { Height=1, Frame=32, Finished=t>=end };
            switch(kind)
            {
                case Kind.Pounce:
                    p.Prop = Item.Mouse;
                    p.PropWidth = 51*scale;
                    p.PropX = 63 + landingX - 170 - 13*scale - 62*(1-Ease((t-.33f)/.6f));
                    p.X = -112 + 24*Ease((t-.16f)/.76f);
                    p.Frame = t<.19f ? 32 : t<1.03f ? 53 : 54;
                    if(t>=1.03f && t<1.62f) p.Height=1+.022f*Sin(31*(t-1.03f));
                    if(t>=1.62f){
                        float u=Math.Min(1,(t-1.62f)/.42f);
                        p.X=-88+151*u;
                        p.Y=4*49*scale*u*(1-u);
                        p.Frame=u<.81f?55:56;
                        if(u<.81f) p.TiltDegrees= -39*u;
                        if(t>2.04f) p.Height=1-.065f*Sin(3.14159f*Ease((t-2.04f)/.25f));
                        if(t>2.84f) p.Frame=t<3.22f?53:32;
                    }
                    break;
                case Kind.Roll:
                    p.Frame = t<.21f?35:t<.86f?61:t<2.54f?62:t<3.27f?61:35;
                    if(p.Frame==62){
                        float v=(t-.86f)/1.68f;
                        p.TiltDegrees=5.5f*Sin(6.283185f*v*2)*Sin(3.14159f*v);
                        p.Y=2.8f*Math.Abs(p.TiltDegrees)/5.5f;
                        p.X=6*Sin(6.283185f*v);
                    }
                    break;
                case Kind.Knead:
                    p.Prop=Item.Quilt;
                    p.PropWidth=326*scale;
                    p.PropY=-23*scale;
                    p.Y=13*scale;
                    if(t>=.25f && t<4.06f){
                        float beat=(t-.25f)*1.58f+.12f*Sin(3*t);
                        float v=beat-(float)Math.Floor(beat);
                        p.Frame=v<.5f?63:64;
                        p.Height=1-.025f*(1-Cos(12.56637f*v));
                        p.Y-=2.2f*(1-Cos(12.56637f*v))*scale;
                    }else if(t>=4.06f) p.Frame=t<4.34f?35:36;
                    break;
                case Kind.TailChase:
                    p.Frame=t<.18f?32:59;
                    if(t>=.7f && t<3.26f){
                        float turns=(t-.7f)/1.28f;
                        float v=turns-(float)Math.Floor(turns);
                        p.X=49*scale*Cos(6.283185f*v)-49*scale;
                        p.Y=5*scale*Sin(6.283185f*v);
                        p.Left=v<.5f;
                        p.Frame=v<.085f||v>=.92f||Math.Abs(v-.5f)<.087f?60:59;
                        p.TiltDegrees=p.Frame==60?3*Sin(12.56637f*v):0;
                    }else if(t>=3.26f) p.Frame=t<3.54f?59:32;
                    break;
                case Kind.Rub:
                    p.Prop=Item.Stool;
                    p.PropX=124;
                    p.PropWidth=154;
                    // Contact the front edge of the cushion.
                    p.X=124-77+4-(cheekX-170);
                    if(t<.55f||t>=3.02f){
                        float v=Ease(t<.55f?t/.55f:(end-t)/.58f);
                        p.X-=48*(1-v);
                        p.Frame=(int)(v*16);
                        if(t>3.02f) p.Frame=32;
                    }else{
                        p.Frame=65;
                        float v=(t-.55f)/2.47f;
                        float pressure=.5f-.5f*Cos(18.84956f*v);
                        p.Height=1-.074f*pressure;
                        p.X+=6*pressure;
                    }
                    break;
                case Kind.Zoomies:
                    float leg=(t-.3f)/.81f;
                    if(leg<0){ p.X=-146; p.Frame=54; break; }
                    if(leg>=4){ p.X=-146; p.Frame=t<3.68f?54:32; break; }
                    int pass=(int)leg;
                    float q=leg-pass;
                    p.Left=(pass&1)==1;
                    p.X=(p.Left?-1:1)*(-146+292*Ease(q));
                    float cycle=(q*3)-(float)Math.Floor(q*3);
                    p.Frame=q<.07f||q>.93f?54:cycle<.49f?57:58;
                    p.Y=p.Frame==54?0:scale*(p.Frame==57?11*Sin(6.28f*cycle):3);
                    break;
                case Kind.Butterfly:
                    p.Prop=((int)(t*11)%2)==0?Item.Open:Item.Folded;
                    p.PropWidth=p.Prop==Item.Open?49:33;
                    p.X=-50;
                    p.PropX=115+49*Sin(3.15f*t)+25*Cos(5.4f*t);
                    p.PropY=185*scale+18*Sin(5.4f*t)+9*Cos(9*t)+23*(1-Ease(t/.7f)+Ease((t-4.49f)/.71f));
                    p.Frame=t<.29f||t>4.95f?34:66;
                    if((t>1.14f&&t<1.69f)||(t>3.26f&&t<3.98f)){
                        p.Frame=67;
                        p.Height=1+.027f*Sin(t*12);
                    }
                    break;
                case Kind.Curl:
                    p.Prop=Item.Bassinet;
                    p.PropWidth=215;
                    p.PropX=149;
                    p.X=149-107.5f-(curlEdge-170)-50;
                    p.Frame=t<.51f?34:t<.82f?35:t<1.38f?61:68;
                    if(p.Frame==68)p.Height=1+.014f*Sin((t-1.38f)*2.5f);
                    break;
            }
            return p;
        }
    }
}
