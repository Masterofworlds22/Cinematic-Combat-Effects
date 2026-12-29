using UnityEngine;
using Verse;

namespace FieldEffects
{
    internal static partial class Paint
    {
        // Main detonation by Masterofworlds22, adapted from Super Destroyer.
        internal static partial class Cloud
        {
            internal static void Eagle500(Vector3 point, int age, int seed, Color sky, bool water, bool hard)
            {
                Color soil = water ? new Color(.70f,.90f,1) : hard ? new Color(.80f,.78f,.73f) : new Color(.84f,.655f,.445f);
                Detonation(point.WithY(Altitude + .001f), seed, age, sky, soil, water);
            }

            static void Detonation(Vector3 p,int seed,float t,Color sky,Color soil,bool water)
            {
                float flash=Bell(t/6.6f);
                float after=Bell((t-4)/27);
                Color lit=Color.Lerp(sky,Color.white,Sat(.16f+after*.95f));
                Color dirt=soil*lit;
                float firelight=Bell((t-8)/22);
                Color smokeColor=Color.Lerp(new Color(.31f,.295f,.28f)*lit,new Color(.92f,.55f,.285f),firelight*.64f);
                // Hot gas outruns the denser soil rolling along the ground.
                float pressure=1.4f+11.3f*Growth(t*.103f);
                float front=2.26f*pressure;
                Sheet(shock,p,front,front*.92f,0,Color.Lerp(warm,Color.white,.71f),.88f*(1-Ease((t-5)/22)));
                Sheet(glow,p,41,36,0,warm,.96f*flash+after*.32f);
                Sheet(glow,p,22,1.15f,0,Color.white,flash*1.6f);
                Sheet(glow,p,15f,13f,0,warm,flash*2.4f);

                for (int i=0;i<32;i++)
                {
                    int k=unchecked(seed+813*i);
                    float a=i*Tau/32f+.10f*Unit(k+1), bias=Unit(k+3);
                    float local=t-Unit(k+2)*4f;
                    if (local<0) continue;
                    float spread=Growth(local*(.052f+.025f*bias));
                    Vector3 d=Dir(a);
                    float r=(7.1f+3.25f*bias)*spread;
                    Vector3 pos=p+d*r+Vector3.forward*(.44f+local*.011f);
                    float size=(1.18f+1.8f*spread+.02f*local)*(.81f+.36f*Unit(k+4));
                    float opacity=(1-Ease((local-11)/(47+30*bias)));
                    if (opacity>0)
                    {
                        Sheet(ash,pos,size*1.26f,size*.78f,90+d.AngleFlat()+13*Unit(k+5),
                            dirt*(.76f+.56f*bias),opacity*.83f);
                        if(i%2==0)
                            Sheet(ash,pos-d*1.37f,size*.86f,size*1.57f,d.AngleFlat(),dirt*.83f,opacity*.68f);
                    }
                }

                // The narrow stem is deliberately darker than the top. It rolls
                // through the fast, incandescent center instead of lifting a disc.
                float climb=Growth(t*.029f), tail=1-Ease((t-72)/151);
                Vector3 wind=new Vector3(.011f*t,0,.006f*t);
                for(int i=0; i<17; i++)
                {
                    int k=unchecked(seed+37*i+317);
                    float a=Unit(k),d=Unit(k+1);
                    float rise=(i+.5f)/17;
                    float h=(.5f+8.25f*rise)*climb;
                    float width=(2.35f+2.05f*d+rise*1.9f)*(.4f+climb*.67f)+.013f*t;
                    Vector3 at=p+wind*rise+new Vector3((2*a-1)*(.54f+rise*1.25f),0,h);
                    Sheet(smoke,at,width,width*1.3f,65*(d-.5f)+t*(a-.5f)*.62f,smokeColor*(.76f+.38f*a),tail*.93f);
                }
                for(int i=0; i<21; i++)
                {
                    int k=unchecked(seed+47*i+67);
                    float b=Unit(k+2), a=i*2.4f, power=Unit(k+3);
                    float dt=t-1-b*11f;
                    if(dt<0) continue;
                    float size=(2.6f+power*3.3f)*(.38f+.8f*Growth(dt/12f))+.010f*dt;
                    float width=1.95f+3.25f*power;
                    Vector3 v=Dir(a);
                    float offset=width*(.25f+climb*.78f);
                    Vector3 center=p+wind+new Vector3(v.x*offset,0,(7.2f+4.9f*b)*climb+v.z*offset*.46f);
                    float roll=47*v.x+v.x*dt*.47f;
                    float dissipation=1-Ease((dt-43-36*b)/(90+32*power));
                    Color grey=smokeColor*(.86f+.81f*power);
                    if (water) grey=Color.Lerp(grey,lit,.43f);
                    Sheet(smoke,center,size*1.24f,size,roll,grey,.91f*dissipation);
                }
                for (int i=0;i<15;i++)
                {
                    int k=unchecked(seed+181*i+26);
                    float b=Unit(k+1), h=Unit(k+2), dt=t-b*6f;
                    if (dt < 0) continue;
                    float progress=Growth((dt+2)*.107f);
                    float strength=1-Ease((dt-12)/(23+27*h));
                    if (strength<=0) continue;
                    Vector3 d=Dir(i*2.4f);
                    Vector3 pos=p+new Vector3(d.x*(.74f+4f*b)*progress,0,(h*6.8f+2)*climb+d.z*2.2f*progress);
                    float width=(3.35f+3f*Unit(k+4))*progress;
                    Sheet(i%2==0 ? fire : flame,pos,width,width*(.96f+.46f*h),
                        (Unit(k+3)-.5f)*87f+dt*d.x*.77f,Color.Lerp(ember,Color.white,Sat(strength*1.24f)),strength);
                    Sheet(glow,pos,width*1.21f,width*1.16f,0,ember,.23f*strength*strength);
                }
                // Local white-hot impulse gives way to orange, then smoke.
                float lift=Growth((t+2)*.078f);
                Vector3 heart=p+Vector3.forward*3.75f*climb;
                Sheet(flame,heart,10.5f*lift,11.6f*lift,-14,Color.white,1-Ease((t-7)/28));
                Sheet(glow,heart,17,14,0,gold,after*.83f);
                Sheet(glow,heart,10.2f,11.6f,0,warm,2.14f*Bell((t-5)/9f));
                Sheet(glow,p,19,5,0,ember,.26f*Bell((t-16)/27f));
                if (t<86) Ejecta(p,seed,t,water,dirt);
            }

            static void Ejecta(Vector3 p,int seed,float t,bool water,Color dirt)
            {
                // Longer ballistic arcs than the contact spray. No damage or
                // interaction with the native CE fragment/projectile simulation.
                for(int i=0;i<75;i++)
                {
                    int k=unchecked(seed+273*i);
                    float life=20f+Unit(k)*52f, bias=Unit(k+2);
                    float age=t-Unit(k+3)*6, f=age/life;
                    if(f<0 || f>1) continue;
                    Vector3 dir=Dir(i*2.39996f);
                    Vector3 range=dir*(4.4f+8.4f*bias);
                    float up=1.6f+7.3f*Unit(k+1);
                    Vector3 at=p+range*(f*(2-f))+Vector3.forward*(4*up*f*(1-f));
                    Vector3 speed=(2f-2f*f)*range+Vector3.forward*((4-8*f)*up);
                    float angle=speed.AngleFlat();
                    float width=.08f+.20f*Unit(k+4), length=.16f+speed.MagnitudeHorizontal()*.064f*(1-f);
                    float opacity=1-Ease((f-.58f)/.42f);
                    if (i%3==0)
                    {
                        Sheet(slab,at,width*1.4f,width*1.68f,angle+age*11f,water ? dirt : dirt*.45f,opacity);
                        if (age<18)
                            Sheet(ash,at-speed*.051f,width*2.7f,length*2.5f,angle,dirt*.72f,opacity*.65f);
                    }
                    else
                    {
                        Color c=Color.Lerp(ember,warm,1-f);
                        Sheet(glow,at,width*.58f,length*1.8f,angle,c,2.8f*opacity);
                        Sheet(glow,at,width*2.1f,width*2.4f,angle,ember,opacity*.61f);
                    }
                }
            }
        }
    }
}
