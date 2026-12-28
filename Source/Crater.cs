using System;
using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace FieldEffects
{
    // A visual overlay. No terrain, filth, pathing or heat is written. Save only logical data.
    internal sealed class Crater : IExposable, IDisposable
    {
        const int Day=60000, Life=5*Day;
        const float MaxRadius=14.45f;
        IntVec3 cell;
        int born, rain, seed, lastView;
        float radius;
        List<string> surface;
        Texture2D texture;
        Material mat;
        // A native antigrain pit remains selectable and fillable. Only the soot over it changes.
        RimWorld.Crater nativePit;
        bool dirty;
        int Side => 2*Mathf.CeilToInt(radius-.5f)+1;
        int Scale => Side==3 ? 48 : Side==5 ? 32 : Math.Min(16, 224/Side);
        int Width => Side*Scale;
        float Radius => radius;
        public Crater() { }

        static string At(Map map, IntVec3 c)
        {
            if (!c.InBounds(map) || c.GetRoof(map)?.isThickRoof==true) return "";
            var t=map.terrainGrid.TerrainAtIgnoreTemp(map.cellIndices.CellToIndex(c));
            if (t==null || t.IsWater || t.extinguishesFire || t==TerrainDefOf.Space || t.burnDamage>0) return "";
            return t.defName;
        }
        IntVec3 Tile(int i) => cell + new IntVec3(i%Side-Side/2,0,i/Side-Side/2);

        internal static Crater Create(Map map, Blast b)
        {
            if (b.center.Fogged(map) || string.IsNullOrEmpty(At(map,b.center))) return null;
            // Retain the compact bowl. Beyond five cells the scar grows more slowly than the pressure front.
            float size = .49f + .83f * Mathf.Min(b.radius,5f) + .32f * Mathf.Max(0,b.radius-5f);
            var m = new Crater { cell=b.center, born=b.born, seed=b.seed,
                radius=Mathf.Clamp(Mathf.Min(size,MaxRadius)*(b.hard?.78f:1),.65f,MaxRadius), surface=new List<string>() };
            for(int i=0;i<m.Side*m.Side;i++) m.surface.Add(At(map,m.Tile(i)));
            return m;
        }
        public void ExposeData()
        {
            Scribe_Values.Look(ref cell,"cell");
            Scribe_Values.Look(ref born,"created");
            Scribe_Values.Look(ref rain,"rain");
            Scribe_Values.Look(ref seed,"seed");
            Scribe_Values.Look(ref radius,"radius");
            Scribe_Collections.Look(ref surface,"terrain",LookMode.Value);
        }
        internal bool Valid(Map map) => cell.InBounds(map) && float.IsFinite(radius) && radius>=.65f && radius<=MaxRadius
            && surface!=null && surface.Count==Side*Side && rain>=0 && rain<Life;
        internal bool Weather(Map map,int now)
        {
            if(!cell.Roofed(map)) rain+=Mathf.RoundToInt(250*Mathf.Clamp01(map.weatherManager?.RainRate ?? 0));
            if(now-born+rain>=Life) return false;
            if(mat!=null && now-lastView>600) Dispose();
            bool any=false;
            for(int i=0;i<surface.Count;i++)
            {
                if(string.IsNullOrEmpty(surface[i])) continue;
                if(surface[i]!=At(map,Tile(i))) { surface[i]=""; dirty=true; }
                else any=true;
            }
            return any;
        }

        // Seeded noise uses no simulation random numbers. The broad dirt lip
        // breaks into narrow streaks in the direction of the pressure wave.
        static float Hash(int a,int b)
        {
            uint n=unchecked((uint)a*0x9e3779b9u^(uint)b*0x85ebca6bu);
            n^=n>>16; n*=0x7feb352du; n^=n>>15; n*=0x846ca68bu;
            return ((n^(n>>16))&65535)/65535f;
        }

        static float Noise(float a,float b)
        {
            int u=Mathf.FloorToInt(a), v=Mathf.FloorToInt(b);
            float p=a-u, q=b-v;
            return Mathf.Lerp(Mathf.Lerp(Hash(u,v),Hash(u+1,v),p),Mathf.Lerp(Hash(u,v+1),Hash(u+1,v+1),p),q);
        }

        Color32 Soot(int u,int v)
        {
            float dx=(u+.5f)/Scale-.5f*Side, dz=(v+.5f)/Scale-.5f*Side;
            float d2=dx*dx+dz*dz;
            if (d2>Radius*Radius) return default;
            float r=Mathf.Sqrt(d2);
            float a=(seed&1023)*.73f, b=((seed>>10)&1023)*.93f;
            float freq=1f+1.2f/Radius;
            float rock=Noise(a+dx*1.4f*freq,b+dz*1.4f*freq), ash=Noise(b+dx*5.8f*freq,a+dz*5.8f*freq);
            float dust=Hash(seed+u,v);
            float inv=1f/Mathf.Max(.10f,r);
            float ray=Noise(a+dx*inv*12f,b+dz*inv*12f);
            float fine=Noise(b+dx*inv*36f,a+dz*inv*36f);
            // Keep grit at ground scale while widening the bowl and the ejecta fan.
            float distance=r*(4.8f/Radius);
            // Keep the rim ragged even on sub-two-cell charges. Break up regular radial streaks.
            distance += Mathf.Clamp01(distance*.65f) * (.38f*(ray-.5f)+.43f*(rock-.5f));
            float broken=distance+.92f*(rock-.5f)+.53f*(ash-.5f)+.45f*(dust-.5f);
            float pit=1f-Mathf.SmoothStep(0,1,(broken-.65f)/1.27f);
            float lip=Mathf.Max(0,1f-Mathf.Abs(broken-1.95f)/.64f);
            float fringe=Mathf.Clamp01((ray*.67f+fine*.33f-.36f)*2.2f);
            float fan=Mathf.Clamp01((3.15f+1.75f*fringe-broken)/1.38f);
            float grit=.4f*ash+.35f*dust+.25f*rock;
            float value=.033f+.069f*grit+lip*(.047f+.16f*ash)-.025f*pit+.056f*(fine-.5f);
            float alpha=pit*.48f+lip*.24f+fan*(.28f+.68f*fringe)+.30f*(grit-.5f);
            {
                // An eroded edge catches the light on the near wall of the hollow.
                float edge=distance+.38f*(rock-.5f)+.24f*(ash-.5f)+.22f*(ray-.5f);
                float wall=Mathf.Clamp01(1f-Mathf.Abs(edge-1.84f)*2.65f);
                float hollow=1f-Mathf.SmoothStep(0f,1f,(edge-1.12f)/.92f);
                float slope=Mathf.Clamp01(.48f-.40f*dz*inv+.17f*dx*inv);
                value+=wall*(.045f+.24f*slope)*(.56f+.72f*grit)-hollow*.017f;
                alpha=Mathf.Max(alpha,.76f*hollow+.45f*wall+.14f*(dust-.5f));
            }
            float chip=Noise(a+dx*9f,b+dz*9f);
            alpha=Mathf.Clamp01(alpha)*Mathf.Clamp01((4.8f-distance)*1.55f);
            alpha*=Mathf.Lerp(.75f+.20f*chip,.56f+.46f*ash,Mathf.Clamp01((distance-1.5f)*.65f));
            if(nativePit!=null && r<1.78f)
                alpha*=Mathf.SmoothStep(.57f,1f,r-.78f);
            return new Color(value*1.17f,value*1.03f,value*.90f,alpha);
        }

        void Build(Map map)
        {
            nativePit=null;
            if(radius>=3f)
                foreach(var thing in cell.GetThingList(map))
                    if(thing is RimWorld.Crater pit && pit.Position==cell && pit.def.defName=="CraterMedium")
                    {
                        nativePit=pit;
                        break;
                    }
            if(texture==null)
            {
                texture=new Texture2D(Width,Width,TextureFormat.RGBA32,false) {
                    name="CCE ground",filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp };
                mat=new Material(ShaderDatabase.Transparent) {
                    name="CCE scorch",mainTexture=texture };
            }
            // The game's medium pit uses the transparent queue at 2900.
            mat.renderQueue=nativePit==null?2889:2901;
            var pixels=new Color32[Width*Width];
            for(int i=0;i<pixels.Length;i++)
            {
                int u=i%Width,v=i/Width;
                if(!string.IsNullOrEmpty(surface[v/Scale*Side+u/Scale])) pixels[i]=Soot(u,v);
            }
            texture.SetPixels32(pixels);
            texture.Apply(false,false);
            dirty=false;
        }
        internal void Draw(Map map,CellRect view,int now,ref int lastBuild)
        {
            if(!view.ExpandedBy(Side/2).Contains(cell) || cell.Fogged(map)) return;
            int age=now-born+rain;
            if(age<4 || age>=Life) return;
            lastView=now;
            if(mat==null || dirty || (nativePit!=null && !nativePit.Spawned))
            {
                if(lastBuild==Time.frameCount) return;
                Build(map);
                lastBuild=Time.frameCount;
            }
            mat.color=new Color(1,1,1,Mathf.Clamp01((Life-age)/(float)(Life-Day)));
            Vector3 p=cell.ToVector3Shifted().WithY(AltitudeLayer.Filth.AltitudeFor());
            Graphics.DrawMesh(MeshPool.plane10,Matrix4x4.TRS(p,Quaternion.identity,new Vector3(Side,1,Side)),mat,0);
        }
        public void Dispose()
        {
            if(mat!=null) UnityEngine.Object.Destroy(mat);
            if(texture!=null) UnityEngine.Object.Destroy(texture);
            mat=null; texture=null; nativePit=null;
        }
    }
}
