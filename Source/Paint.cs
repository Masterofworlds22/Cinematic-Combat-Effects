using UnityEngine;
using Verse;

namespace FieldEffects
{
    // Scaled from Super Destroyer's Eagle, autocannon and Gatling contact renderers.
    // The same eight procedurally generated textures serve every shot. No simulation RNG.
    internal static class Paint
    {
        internal static float Height => AltitudeLayer.FogOfWar.AltitudeFor() - .025f;
        static int BaseQueue => (MatBases.FogOfWar?.renderQueue ?? 3175) - 9;
        internal static Color Ambient(Map map)
        {
            if (map.skyManager == null || map.Biome?.disableSkyLighting == true) return Color.white;
            Color c = map.skyManager.CurSky.colors.sky;
            return new Color(c.r, c.g, c.b, 1);
        }
        internal static void Flush() => light?.Flush();

        internal static void Burst(Blast blast, int age, Color sky)
        {
            if (glow == null) Prepare();
            if (blast.radius < 1.3f) Compact(blast,age,sky);
            else Plume(blast,age,sky);
        }

        static Material smoke, ash, flame, fire, shock, glow, grit, slab;
        static MaterialPropertyBlock tint;
        static DrawBatch light;
        const float Tau = Mathf.PI*2;
        static float Sat(float x) => Mathf.Clamp01(x);
        static float Ease(float x) { x=Sat(x); return x*x*(3-2*x); }
        static float Bell(float x) => Mathf.Exp(-x*x);
        static float Growth(float x) => 1f-Mathf.Exp(-Mathf.Max(0,x));
        static float Unit(int key)
        {
            uint v=unchecked((uint)key*0x9e3779b9u);
            v^=v>>16; v*=0x7feb352du; v^=v>>15; v*=0x846ca68bu;
            return ((v^(v>>16))&65535)/65535f;
        }

        static float Noise(float u,float v)
        {
            int x=Mathf.FloorToInt(u), z=Mathf.FloorToInt(v), i=unchecked(x+23801*z);
            float a=Ease(u-x), b=Ease(v-z);
            return Mathf.Lerp(Mathf.Lerp(Unit(i),Unit(i+1),a),Mathf.Lerp(Unit(i+23801),Unit(i+23802),a),b);
        }

        // A fixed set of small, reusable masks. The displaced rim, folds and
        // illuminated undersides travel with each rolling parcel of smoke.
        static Color Billow(float x,float z,int type)
        {
            float u=x+type*7.4f+8, v=z+type*13.7f-3;
            float w=Noise(u*2.45f,v*2.45f)-.5f, q=Noise(u*2.74f+3,v*2.81f)-.5f;
            u+=q*.27f; v+=w*.25f;
            float n=Noise(u*5,v*5), f=Noise(u*13.5f,v*13.5f), k=Noise(u*30,v*30);
            float r=Mathf.Sqrt(x*x+z*z);
            float texture=w*.45f+q*.27f+.42f*(n-.5f)+.24f*(f-.5f)+.1f*(k-.5f);
            float density=1.03f-1.10f*r+texture;
            float edge=1f-Ease((r-.72f)/.27f);
            if (type<2)
            {
                float t=Sat(.72f+.38f*texture+.15f*z-.12f*r+.17f*(f-.5f));
                return new Color(t,t,t,edge*Ease(density*1.8f));
            }
            float h=Sat(density*.91f+.14f-.19f*z+.16f*(f-.5f));
            Color c=Color.Lerp(new Color(.21f,.066f,.035f),new Color(.995f,.265f,.025f),Ease((h-.05f)*2.1f));
            c=Color.Lerp(c,new Color(1,.81f,.23f),Ease((h-.38f)*2.66f));
            c=Color.Lerp(c,new Color(1,1,.89f),Ease((h-.70f)*3.7f));
            c.a=Ease(density*3.8f)*edge;
            return c;
        }

        static Material Mask(string name,int size,int queue,bool additive,System.Func<float,float,Color> profile)
        {
            var t=new Texture2D(size,size,TextureFormat.RGBA32,false) {
                name="Field_"+name,filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp };
            var data=new Color32[size*size];
            for (int y=0; y<size; y++)
            for (int x=0; x<size; x++) data[y*size+x]=profile(2f*x/(size-1)-1,2f*y/(size-1)-1);
            t.SetPixels32(data);
            t.Apply(false,true);
            return new Material(additive ? ShaderDatabase.MoteGlow : ShaderDatabase.TransparentPostLight) {
                name=t.name, mainTexture=t, renderQueue=BaseQueue+queue };
        }

        static void Prepare()
        {
            light=new DrawBatch();
            tint=new MaterialPropertyBlock();
            ash=Mask("Dust",88,0,false,(x,z)=>Billow(x,z,0));
            smoke=Mask("Smoke",112,1,false,(x,z)=>Billow(x,z,1));
            fire=Mask("Ember",112,2,false,(x,z)=>Billow(x,z,2));
            flame=Mask("Fire",112,3,false,(x,z)=>Billow(x,z,3));
            shock=Mask("Pressure",192,4,false,(x,z)=>{
                float r=Mathf.Sqrt(x*x+z*z);
                float d=r-.88f+.012f*(Noise(x*11,z*11)-.5f);
                float front=Bell(d*54f), trough=Bell((d+.049f)*24f);
                float v=.12f+.88f*front;
                return new Color(v,v,v,Sat(front+.45f*trough));
            });
            grit=Mask("Soil",32,5,false,(x,z)=>{
                float a=1-Ease((Mathf.Abs(x+.19f*z)+.48f*Mathf.Abs(z)-.62f)/.18f);
                return new Color(.9f,.8f,.68f,a*Sat((.96f-Mathf.Abs(z))*6f));
            });
            slab=Mask("Spall",24,6,false,(x,z)=>{
                float d=Mathf.Max(Mathf.Abs(x-.23f*z),Mathf.Abs(z+.12f*x))+.2f*Mathf.Abs(x);
                float v=.54f+.27f*z-.17f*x;
                return new Color(v,v,v,1-Ease((d-.56f)*9f));
            });
            glow=Mask("Light",64,7,true,(x,z)=>{
                float p=Mathf.Exp(-6.6f*(x*x+z*z));
                return new Color(p,p,p,1);
            });
        }

        static void Sheet(Material mat,Vector3 p,float size,float height,float angle,Color c,float opacity)
        {
            if (opacity<.008f || size<.01f || height<.01f) return;
            var pose=Matrix4x4.TRS(p,Quaternion.AngleAxis(angle,Vector3.up),new Vector3(size,1,height));
            if (ReferenceEquals(mat,glow))
            {
                light.DrawMesh(MeshPool.plane10,pose,mat,0,new Color(c.r*opacity,c.g*opacity,c.b*opacity,1),true);
                return;
            }
            c.a=Sat(opacity);
            tint.Clear();
            tint.SetColor("_Color",c);
            Graphics.DrawMesh(MeshPool.plane10,pose,mat,0,null,0,tint);
        }

        static Vector3 Dir(float a) => new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
        static readonly Color gold = new Color(1,.57f,.12f);
        static readonly Color warm = new Color(1,.82f,.44f);
        static readonly Color ember = new Color(1,.28f,.028f);

        static void Compact(Blast hit,int age,Color sky)
        {
            Vector3 p = hit.center.ToVector3Shifted().WithY(Height);
            float scale = .67f+.34f*hit.radius;
            // Scale displacements and sprite dimensions around the same physical contact.
            void Sheet(Material mat, Vector3 at, float w, float h, float angle, Color color, float alpha)
                => Paint.Sheet(mat,p+(at-p)*scale,w*scale,h*scale,angle,color,alpha);

            int k = hit.seed;
            float a = age*.77f, pulse = Bell(a / 3.4f), hot = Bell(a / 7.2f);
            float rise = Growth((a + 1) * .16f);
            float fade = 1f - Ease((a - 6) / 38f);
            Color soil = hit.water ? new Color(.71f, .88f, 1f)
                : hit.hard ? new Color(.68f, .66f, .62f) : new Color(.74f, .56f, .36f);
            Color ambient = Color.Lerp(sky, Color.white, .11f + .84f * hot);
            Vector3 kick = hit.forward * (rise * .37f);
            if (a < 14)
            {
                float diameter = .64f + 3.55f * Growth((a + 1) * .19f);
                Sheet(shock, p, diameter, diameter * (hit.water ? .66f : .83f), k % 90, ambient,
                    (hit.water ? .84f : .44f) * (1f - Ease(a / 13f)));
                Sheet(glow, p, 5.5f, 5.5f, 0, ember, 1.32f * pulse);
                Sheet(glow, p, 2.7f, 2.4f, 0, warm, 2.62f * pulse);
                Sheet(fire, p + kick, 1.02f + .81f * rise, 1.29f + rise, k % 180, Color.white, hot);
            }
            // Broad, low cloud swept along the line of the hit. Keep
            // airborne bursts clear of soil, stone and surface spray.
            if (!hit.airborne)
            {
                for (int i = 0; i < 6; i++)
                {
                    int seed = unchecked(k + i * 301);
                    Vector3 radial = Dir(i * Tau / 6 + .62f * Unit(seed));
                    Vector3 at = p + kick + radial * ((.57f + .73f * Unit(seed+1)) * rise);
                    float lift = (.52f + .74f * Unit(seed+2)) * rise;
                    if (hit.water) lift *= 1.36f;
                    float w = (.45f + rise * .92f + a * .009f) * (.81f + .39f * Unit(seed+3));
                    Sheet(ash, at + Vector3.forward * (.48f * lift), w, w + lift, radial.x * 35,
                        soil * ambient, .83f * fade);
                }
            }
            if (!hit.water)
            {
                for (int i = 0; i < 3; i++)
                {
                    Vector3 at = p + kick * (i * .46f) + new Vector3((Unit(k+i)-.5f) * rise, 0, i * rise * .37f + a * .014f);
                    float w = .56f + rise * .96f + .28f * Unit(k-i);
                    Color smokeTint = Color.Lerp(new Color(.31f,.30f,.28f),new Color(1,.46f,.14f),hot);
                    Sheet(smoke, at, w, w * (1 + i * .18f), Unit(k+i) * 360, smokeTint * ambient, .85f * fade);
                }
            }
            if (!hit.water && a<22)
            {
                float burn = 1-Ease((a-4)/18);
                for (int i=0; i<3; ++i)
                {
                    float size = (.83f+.75f*Unit(k+i+8))*rise;
                    var at = p+kick*.54f+Dir(i*2.09f)*(.49f*rise)+Vector3.forward*(.6f*rise+.021f*a);
                    Sheet(flame,at,size,1.15f*size,k%90+35*i+2*a,Color.Lerp(ember,Color.white,burn),burn*.94f);
                }
            }
            if (a > 26) return;
            // Ballistic flecks are drawn only. They never create extra hits.
            for (int i = 0; i < 13; i++)
            {
                int seed = unchecked(k + i * 631);
                float t = (a + .4f) / (11 + 15 * Unit(seed));
                if (t >= 1f) continue;
                bool spark = !hit.water && (hit.airborne || i < (hit.hard ? 8 : 5));
                Vector3 radial = hit.forward * (.65f * Unit(seed+1))
                    + Dir(i * 2.4f + Unit(seed+2)) * (1.1f + 1.26f * Unit(seed+3));
                float h = (.57f + 1.05f * Unit(seed+4)) * (hit.water ? 1.25f : 1f);
                Vector3 pos = p + radial * t + Vector3.forward * (4 * h * t * (1 - t));
                float yaw = (radial + Vector3.forward * (4 * h * (1 - 2 * t))).AngleFlat();
                float opacity = 1f - Ease((t - .38f) / .62f);
                if (spark)
                    Sheet(glow, pos, .09f, .17f + .68f * hot, yaw, Color.Lerp(warm, ember, t), 3.1f * opacity);
                else
                    Sheet(hit.hard ? slab : grit, pos, .072f + .067f * Unit(seed+5), hit.water ? .23f : .15f,
                        yaw, soil * ambient * (hit.water ? 1.4f : .49f), opacity);
            }
        }

        static void Plume(Blast b0,int age,Color sky)
        {
            Vector3 p=b0.center.ToVector3Shifted().WithY(Height);
            float scale=Mathf.Clamp(.158f+.135f*b0.radius,.29f,1.18f);
            bool elevated=b0.airborne, water=b0.water, hard=b0.hard;
            Vector3 heading=b0.forward;
            int seed=b0.seed;
            // Scale displacements and sprite dimensions around the same physical contact.
            void Sheet(Material mat, Vector3 at, float w, float h, float angle, Color color, float alpha)
                => Paint.Sheet(mat,p+(at-p)*scale,w*scale,h*scale,angle,color,alpha);

            float t=age/Mathf.Clamp(.69f+.056f*b0.radius,.75f,1f), pulse=Bell(t/3.7f), heat=Bell((t-4f)/13f);
            var lightColor=Color.Lerp(sky,Color.white,.12f+.86f*heat);
            var dust=(water ? new Color(.77f,.89f,1f) : hard ? new Color(.65f,.64f,.59f) : new Color(.79f,.62f,.45f))*lightColor;
            var soot=Color.Lerp((water && !elevated ? new Color(.57f,.64f,.68f) : new Color(.30f,.28f,.26f))*lightColor,
                new Color(.97f,.49f,.21f),heat*.65f);
            float spread=Growth((t+1)*.143f), rise=Growth(t*.044f);
            Vector3 drift=heading*(spread*.42f)+new Vector3(.010f*t,0,.005f*t);
            if (t<18)
            {
                float front=1.65f+11.15f*spread;
                Sheet(shock,p,front,front*.88f,0,warm,.57f*(1-Ease((t-2)/16)));
                Sheet(glow,p,14.7f,11.5f,0,warm,.95f*pulse);
                Sheet(glow,p,8.2f,.84f,0,Color.white,1.28f*pulse);
            }

            if (!elevated && t<55)
            {
                for(int i=0;i<11;i++)
                {
                    int k=unchecked(seed+211*i);
                    float a=Unit(k+1), b=Unit(k+2);
                    Vector3 d=Dir(i*Tau/11+.22f*(a-.5f));
                    float r=(3.55f+1.37f*a)*Growth(t*(.087f+.042f*b));
                    float size=(.7f+1.74f*spread+.015f*t)*(.81f+.38f*b);
                    Vector3 at=p+d*r+Vector3.forward*(.18f+t*.011f)+drift*.34f;
                    Sheet(ash,at,size*1.22f,size*.75f,90f+d.AngleFlat(),dust*(.79f+.41f*a),
                        .90f*(1-Ease((t-7)/(32+16*b))));
                }
            }
            // Offset the top of each plume slightly along the flight path.
            for(int i=0;i<7;i++)
            {
                int k=unchecked(seed+31*i+967);
                float a=Unit(k), b=Unit(k+1), h=Unit(k+2), dt=t-1-6*b;
                if (dt<0) continue;
                float size=(1.83f+1.61f*a)*(.47f+spread*.7f)+dt*.014f;
                var at=p+drift+new Vector3((b-.5f)*(2.16f+2*rise),0,(1.7f+3.36f*h)*rise+.015f*t);
                Sheet(smoke,at,size*1.09f,size*(1.06f+.29f*h),a*90f+dt*(b-.5f),
                    soot*(.82f+.44f*h),.83f*(1-Ease((dt-21)/(66+32*a))));
            }
            if (t<39)
            {
                for(int i=0;i<5;i++)
                {
                    int k=unchecked(seed+157*i+32);
                    float a=Unit(k), h=Unit(k+1), dt=t-3.2f*a;
                    if (dt<0) continue;
                    float life=1-Ease((dt-5)/(16+13*h));
                    float size=(2.25f+1.75f*a)*Growth((dt+2f)*.22f);
                    Vector3 at=p+drift*.58f+new Vector3(Dir(i*2.4f).x*1.76f*spread,0,(.54f+3.78f*h)*rise);
                    Sheet(i%2==0 ? flame : fire,at,size,size*(1+.45f*h),a*74f-37f+dt*(a-.5f),
                        Color.Lerp(ember,Color.white,Sat(life*1.36f)),life);
                }
                var heart=p+Vector3.forward*(1.82f*rise);
                Sheet(flame,heart,5.4f*spread,6.25f*spread,seed%45,Color.white,1-Ease((t-3)/17));
                Sheet(glow,heart,9f,8.2f,0,gold,.79f*heat);
                Sheet(glow,heart,5.72f,5.1f,0,warm,2.32f*Bell((t-2f)/5.4f));
            }
            if(t<43)
            {
                for(int i=0;i<16;i++)
                {
                    int k=unchecked(seed+193*i+77);
                    float a=Unit(k), f=t/(15+28*a);
                    if(f>=1) continue;
                    Vector3 range=Dir(i*2.4f)*((1.65f+4.27f*Unit(k+1)));
                    float arc=4f*(1.15f+3.87f*Unit(k+2));
                    var at=p+range*(f*(2-f))+Vector3.forward*(arc*f*(1-f));
                    var speed=range*(2-2*f)+Vector3.forward*(arc*(1-2*f));
                    float opacity=1-Ease((f-.55f)/.45f);
                    if(i%3==0 && !elevated)
                        Sheet(slab,at,.13f+.12f*a,.17f+.12f*a,37*i+9*t,water?dust:dust*.45f,opacity);
                    else
                        Sheet(glow,at,.09f+.046f*a,.16f+.083f*speed.MagnitudeHorizontal()*(1-f),
                            speed.AngleFlat(),Color.Lerp(ember,warm,1-f),2.9f*opacity);
                }
            }
        }

        internal static void Contact(Hit h, int age, Color sky)
        {
            if (glow == null) Prepare();
            bool water = h.surface == Surface.Water;
            bool wood = h.surface == Surface.Wood;
            bool metal = h.surface == Surface.Metal;
            bool hard = h.surface == Surface.Hard;
            int key = h.projectile;
            Vector3 p = h.point;
            Vector3 side = new Vector3(h.forward.z,0,-h.forward.x);
            float a = age, rise = Growth((a+1)*.18f), pulse = Bell(a/1.63f);
            float size = .76f+.44f*Unit(key);
            Color dust = water ? new Color(.77f,.93f,1f) : wood ? new Color(.81f,.56f,.28f)
                : hard || metal ? new Color(.79f,.78f,.73f) : new Color(.88f,.69f,.48f);
            dust *= Color.Lerp(sky,Color.white,.11f+.74f*pulse);
            if (water)
            {
                float w = (.21f+rise*.84f)*size;
                Sheet(shock,p,w,w*.68f,0,dust,.79f*(1-Ease(a/19f)));
            }
            else if (age < 5)
            {
                Sheet(glow,p,.87f*size,.73f*size,0,gold,(metal ? 1.76f : hard ? .98f : .43f)*pulse);
                Sheet(glow,p,.26f,.24f,0,warm,(metal || hard ? 2.4f : .72f)*pulse);
            }
            float width = (.22f+.46f*rise+a*.012f)*size*(metal ? 1 : 1.16f);
            Vector3 kick = h.forward*(rise*(.06f+.22f*Unit(key+1))) + Vector3.forward*(rise*size*(water ? .52f : .32f));
            float fade = 1-Ease((a-2)/20f);
            if (!metal)
                Sheet(ash,p+kick*.62f,width,width*1.48f,kick.AngleFlat(),dust,.74f*fade);
            Sheet(smoke,p+kick,width*.77f,width*1.28f,key%80,dust*1.26f,(metal ? .26f : .49f)*fade);

            if (age>=16) return;
            for (int i=0; i<(metal || wood ? 5 : 4); i++)
            {
                int seed = unchecked(key+391*i);
                float u = Unit(seed+27), f = (a+.35f)/(7+9*u);
                if (f >= 1) continue;
                bool spark = metal || (hard && i==0);
                Vector3 radial = side*(1.4f*Unit(seed+8)-.7f) + h.forward*(Unit(seed+11)-(metal || wood || hard ? -.04f : .37f));
                if (spark) radial *= 1.6f;
                float height = (water ? .72f : .43f)*(.51f+.73f*Unit(seed+3));
                Vector3 at = p+radial*f+Vector3.forward*(4*height*f*(1-f));
                float angle = (radial+Vector3.forward*(4*height*(1-2*f))).AngleFlat();
                float opacity = 1-Ease((f-.42f)/.58f);
                if (spark) Sheet(glow,at,.064f+.048f*u,.14f+.49f*Bell(a/4.1f),angle,
                    Color.Lerp(warm,ember,f),2.8f*opacity);
                else Sheet(hard ? slab : grit,at,.059f+.048f*u,(wood ? .22f : .10f)+.14f*Bell(a/4f),angle,
                    water ? dust*1.42f : dust*(wood ? .67f+u*.56f : .58f),opacity);
            }
        }
    }
}
