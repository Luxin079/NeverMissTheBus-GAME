using UnityEngine;

public static class WinterSoundDesign
{
    const int Rate = 22050;
    const float Tau = Mathf.PI*2;

    public enum Location { School, Street, Bus, Forest }
    public enum Surface { Stone, Snow, Wood, Gravel }
    public enum Effect { IdleMotor, MovingMotor, BusDoor, Collision, GateRattle, GateCreak, DoorKnock }

    public static AudioClip Ambience(Location place)
    {
        const float duration=12;
        var stereo=new float[Rate*12*2];
        var random=new System.Random(1944+(int)place);
        float low=0,band=0,side=0;
        for(int i=0;i<stereo.Length/2;i++)
        {
            float t=i/(float)Rate, phase=t/duration*Tau;
            float sample=Noise(random);
            low=Mathf.Lerp(low,sample,.0018f);
            band=Mathf.Lerp(band,sample,.018f);
            side=Mathf.Lerp(side,Noise(random),.012f);
            float gust=.53f+.24f*Mathf.Sin(phase)+.13f*Mathf.Sin(phase*3+.9f);
            float body=place switch
            {
                Location.School => (low*1.35f+band*.11f)*gust+Wave(60,t)*.022f,
                Location.Street => (low*1.75f+band*.14f)*gust+Wave(42,t)*.028f,
                Location.Bus => low*1.0f+band*.19f+(Wave(42,t)+Wave(84,t)*.32f)*.036f,
                _ => (low*2.9f+band*.26f)*gust
            };
            float seam=Mathf.SmoothStep(0,1,Mathf.Min(t,duration-t)/.24f);
            stereo[2*i]=(body+side*.095f*gust)*seam;
            stereo[2*i+1]=(body-side*.095f*gust)*seam;
        }
        return Clip(place+" winter ambience",stereo,2);
    }

    public static AudioClip Footstep(Surface surface, int variation)
    {
        var samples=new float[(int)(Rate*.24f)];
        var random=new System.Random(6813+variation*143+(int)surface*629);
        float slow=0,fast=0;
        for(int i=0;i<samples.Length;i++)
        {
            float t=i/(float)Rate;
            float white=Noise(random);
            slow=Mathf.Lerp(slow,white,.08f);
            fast=Mathf.Lerp(fast,white,.43f);
            float thud=Wave(72+variation*6,t)*Mathf.Exp(-t*31);
            float heel=Mathf.Exp(-t*45);
            float toe=Mathf.Exp(-Mathf.Abs(t-.080f)*34)*.45f;
            float grit=(fast-slow)*(.75f*heel+toe);
            samples[i]=Mathf.Min(1,t*240)*(surface switch
            {
                Surface.Stone => thud*.26f+grit*.21f,
                Surface.Wood => thud*.27f+Wave(158+variation*8,t)*heel*.13f+slow*.11f*heel,
                Surface.Gravel => thud*.15f+grit*.43f,
                _ => thud*.12f+grit*.33f+slow*(heel+toe)*.42f
            });
        }
        return Clip(surface+" step "+(variation+1),samples,1);
    }

    public static AudioClip MakeEffect(Effect effect)
    {
        bool motor=effect==Effect.IdleMotor || effect==Effect.MovingMotor;
        float duration=effect==Effect.Collision ? 1.85f : effect==Effect.GateCreak ? 2.15f : motor ? 2 : .76f;
        var samples=new float[(int)(Rate*duration)];
        var random=new System.Random(794+(int)effect*61);
        float low=0,mid=0, motorHz=effect==Effect.MovingMotor ? 51 : 28;
        for(int i=0;i<samples.Length;i++)
        {
            float t=i/(float)Rate;
            float randomSample=Noise(random);
            low=Mathf.Lerp(low,randomSample,.013f);
            mid=Mathf.Lerp(mid,randomSample,.13f);
            float floor=Wave(61,t)*Mathf.Exp(-t*12);
            if(motor)
            {
                float diesel=Wave(motorHz,t)*.26f+Wave(motorHz*2,t)*.14f+Wave(motorHz*4,t)*.044f;
                samples[i]=diesel*(.88f+.12f*Wave(7,t))+low*.045f;
                continue;
            }
            float envelope=Mathf.Min(1,t*120)*Mathf.SmoothStep(0,1,(duration-t)*9);
            float value=effect switch
            {
                Effect.Collision => floor*.48f+mid*.53f*Mathf.Exp(-t*4.2f)+
                    Wave(38,t)*.24f*Mathf.Exp(-t*5)+randomSample*.18f*Mathf.Exp(-Mathf.Abs(t-.19f)*12),
                Effect.BusDoor => (low*.35f+mid*.12f)*Mathf.Sin(Mathf.PI*t/duration)+
                    Wave(141,t)*.10f*Mathf.Exp(-Mathf.Abs(t-.60f)*30),
                Effect.GateRattle => (Wave(187,t)*.15f+Wave(331,t)*.10f+mid*.36f)*
                    Mathf.Exp(-t*6)*(.36f+.64f*Mathf.Max(0,Wave(15,t))),
                Effect.DoorKnock => WoodKnock(t-.02f, mid) + .88f*WoodKnock(t-.19f, mid) + .72f*WoodKnock(t-.37f, mid),
                _ => (Wave(108,t+.043f*Wave(.84f,t))*.17f+Wave(220,t)*.065f+mid*.44f)*
                    (.30f+.70f*Mathf.Max(0,Wave(5.3f,t)))*Mathf.Sin(Mathf.PI*t/duration)
            };
            samples[i]=value*envelope;
        }
        return Clip(effect.ToString(),samples,1);
    }

    static float WoodKnock(float time, float noise)
    {
        if (time < 0) return 0;
        float thud = Wave(118,time)*.42f + Wave(232,time)*.19f + noise*.34f;
        return thud * Mathf.Min(1,time*550) * Mathf.Exp(-time*39);
    }

    public static AudioClip NightDetail(int kind)
    {
        float duration=kind==0 ? 2.5f : kind==1 ? 2.8f : 4.3f;
        var samples=new float[(int)(Rate*duration)];
        var rng=new System.Random(83+kind*23);
        float band=0;
        for(int i=0;i<samples.Length;i++)
        {
            float t=i/(float)Rate;
            band=Mathf.Lerp(band,Noise(rng),.08f);
            if(kind==0)
            {
                float local=t<.96f ? t : t-.96f;
                float breath=Mathf.Pow(Mathf.Sin(Mathf.PI*Mathf.Clamp01(local/.63f)),2);
                float vibrato=t+.014f*Wave(5.8f,t);
                samples[i]=(Wave(t<.96f ? 243 : 205,vibrato)*.26f+band*.08f)*breath;
            }
            else if(kind==1)
            {
                float snap=Mathf.Exp(-Mathf.Abs(t-.54f)*31)+.75f*Mathf.Exp(-Mathf.Abs(t-1.72f)*25);
                samples[i]=(band*.55f+Wave(111,t)*.10f)*snap;
            }
            else
            {
                float swell=Mathf.Pow(Mathf.Sin(Mathf.PI*t/duration),2);
                samples[i]=(Wave(64,t+.07f*Wave(.55f,t))*.16f+Wave(107,t)*.07f+band*.23f)*swell;
            }
        }
        return Clip(kind==0 ? "Distant owl" : kind==1 ? "Frozen branch creaks" : "Distant winter resonance",samples,1);
    }

    public static AudioClip Score(int mode)
    {
        const int seconds=48;
        var stereo=new float[Rate*seconds*2];
        int[][] chords=mode==2
            ? new[] { new[] {38,45,51}, new[] {35,42,54}, new[] {34,41,49}, new[] {38,44,51} }
            : new[] { new[] {47,54,62}, new[] {43,50,57}, new[] {45,52,59}, new[] {42,49,57} };
        for(int bar=0;bar<8;bar++)
        {
            int[] chord=chords[bar%chords.Length];
            for(int voice=0;voice<chord.Length;voice++)
                Note(stereo,bar*6,8.6f,chord[voice],mode==2 ? .073f : .071f,voice*.31f-.31f,false);
            if(mode==1 && bar%2==1) continue;
            if(mode==2)
            {
                Note(stereo,bar*6+3.4f,4.0f,bar%2==0 ? 63 : 54,.052f,bar%2==0 ? -.5f : .4f,true);
                continue;
            }
            int[][] phrases={new[]{66,62,69},new[]{64,62,57},new[]{64,67,71},new[]{66,61,59}};
            for(int i=0;i<3;i++)
                Note(stereo,bar*6+.43f+i*(i==2 ? 1.56f : 1.13f),4.1f,phrases[bar%4][i],
                    (mode==0 ? .16f : .098f)*(1-i*.10f),i%2==0 ? -.22f : .24f,true);
        }
        return Clip(mode==0 ? "Last bus - winter menu" : mode==1 ? "Empty roads - winter score" : "Beyond the last stop",stereo,2);
    }

    static void Note(float[] stereo,float start,float duration,int midi,float volume,float pan,bool keys)
    {
        float hz=440*Mathf.Pow(2,(midi-69)/12f);
        int frames=stereo.Length/2;
        int onset=Mathf.RoundToInt(start*Rate);
        int count=Mathf.RoundToInt(duration*Rate);
        for(int i=0;i<count;i++)
        {
            float t=i/(float)Rate;
            float envelope=keys
                ? Mathf.Min(1,t*52)*Mathf.Exp(-t*(1.05f+midi*.008f))+Mathf.Min(1,t*8)*Mathf.Exp(-t*1.05f)*.065f
                : Mathf.SmoothStep(0,1,t/1.75f)*Mathf.SmoothStep(0,1,(duration-t)/2.6f)*(.74f+.14f*Wave(.20f,t));
            float fundamental=Wave(hz,t);
            float sample=volume*envelope*(fundamental+(keys
                ? Wave(hz*2.003f,t)*.26f*Mathf.Exp(-t*2.3f)+Wave(hz*3,t)*.055f
                : Wave(hz*1.004f,t)*.35f+Wave(hz*2,t)*.064f));
            int frame=(onset+i)%frames;
            stereo[frame*2]+=sample*(.70f-pan*.28f);
            stereo[frame*2+1]+=sample*(.70f+pan*.28f);
            if(keys)
            {
                stereo[((frame+3563)%frames)*2+1]+=sample*.22f;
                stereo[((frame+5214)%frames)*2]+=sample*.17f;
                stereo[((frame+9240)%frames)*2]+=sample*.068f;
                stereo[((frame+11102)%frames)*2+1]+=sample*.072f;
            }
        }
    }

    static AudioClip Clip(string name,float[] samples,int channels)
    {
        var clip=AudioClip.Create(name,samples.Length/channels,channels,Rate,false);
        clip.SetData(samples,0);
        return clip;
    }

    static float Wave(float hz,float t) => Mathf.Sin(Tau*hz*t);
    static float Noise(System.Random random) => (float)random.NextDouble()*2-1;
}
