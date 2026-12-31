using UnityEngine;

namespace Hanser.Battle
{
    public sealed partial class EclipseTrial
    {
        // 本地实时合成非音乐性反馈。音量、暂停只作用于试玩自身的两个声源。
        enum Cue { Tick, Pick, Open, Swish, Draw, Hit, Crash, Shield, Spark, Bell, Break, Surf, Glitch, Volley, Lock, Lift, Finale }
        AudioSource fx, music;
        AudioClip[] cues;
        bool pausedSound;
        void SetupSound()
        {
            fx=gameObject.AddComponent<AudioSource>();
            fx.playOnAwake=false;
            fx.spatialBlend=0;
            fx.volume=.52f;
            cues=new AudioClip[(int)Cue.Finale+1];
            for(int i=0;i<cues.Length;i++) cues[i]=Effect((Cue)i);
            AudioClip score=Resources.Load<AudioClip>("Eclipse/score");
            if(!score) return;
            music=gameObject.AddComponent<AudioSource>();
            music.clip=score;
            music.volume=.18f;
            music.loop=true;
            music.Play();
        }
        void DisposeSound()
        {
            if(fx) fx.Stop();
            if(music) music.Stop();
        }
        void PlaySound(Cue id)
        {
            if(muted || fx==null) return;
            fx.PlayOneShot(cues[(int)id],id==Cue.Tick ? .16f : id==Cue.Pick ? .39f : .82f);
        }
        void UpdateSound()
        {
            if(fx) fx.mute=muted;
            if(!music) return;
            music.mute=muted;
            bool pause=panel!=Overlay.None;
            music.volume=Linking?.105f:.18f;
            if(pausedSound==pause) return;
            pausedSound=pause;
            if(pause) music.Pause(); else music.UnPause();
        }
        AudioClip Effect(Cue id)
        {
            const int sampleRate=24000;
            float length = id==Cue.Finale?2.26f:id==Cue.Lift?1.66f:id==Cue.Lock?.88f:
                         id==Cue.Tick ? .048f : id==Cue.Pick ? .14f :
                         id==Cue.Bell || id==Cue.Open || id==Cue.Break ? 1.45f :
                         id==Cue.Crash || id==Cue.Surf ? .83f : .53f;
            var samples=new float[(int)(length*sampleRate)];
            var noise=new System.Random((int)id*17+101);
            float last=0, low=0;
            for(int i=0;i<samples.Length;i++)
            {
                float time=i/(float)sampleRate, t=time/length, phase=2*Mathf.PI*time;
                float white=(float)noise.NextDouble()*2-1;
                float high=white-last, sample;
                last=white;
                low=L(low,white,.065f);
                switch(id)
                {
                    case Cue.Lock:
                        sample=(low*1.66f+high*.23f)*Mathf.Exp(-t*12)+
                            .31f*Mathf.Sin(phase*(176-106*t))*Mathf.Exp(-t*7)+
                            .13f*Mathf.Sin(phase*1395)*Mathf.Exp(-t*4);
                        break;
                    case Cue.Lift:
                        float rise=Mathf.Pow(Mathf.Sin(Mathf.PI*t),1.6f);
                        sample=(low*1.46f+white*.14f+.115f*Mathf.Sin(phase*(57+122*t*t)))*rise;
                        break;
                    case Cue.Finale:
                        float rumble=phase*46+13*(1-Mathf.Exp(-time*25));
                        float tail=.66f*Mathf.Exp(-t*4.1f)+.34f*Mathf.Exp(-t*15);
                        sample=(.52f*Mathf.Sin(rumble)+low*1.65f)*tail+
                            high*.29f*Mathf.Exp(-t*17)+white*.18f*Mathf.Exp(-Sqr((t-.16f)*12))+
                            .12f*Mathf.Sin(phase*94)*Mathf.Exp(-t*5);
                        break;
                    case Cue.Tick:
                    case Cue.Pick:
                        sample=(Mathf.Sin(phase*(id==Cue.Tick ? 1650 : 968))*.45f+high*.32f)
                            *Mathf.Exp(-t*8);
                        break;
                    case Cue.Draw:
                    case Cue.Swish:
                        sample=(low*1.33f+white*.129f+high*(id==Cue.Draw?.06f:.01f))*
                            Mathf.Exp(-Sqr((t-.39f)*6.7f));
                        break;
                    case Cue.Surf:
                        float spray=Mathf.Exp(-Sqr((t-.16f)*6))+.41f*Mathf.Exp(-Sqr((t-.43f)*6));
                        sample=low*1.35f*spray + white*.135f*spray+
                            (.29f*Mathf.Sin(phase*(113-78*t))+.13f*high)*Mathf.Exp(-t*9);
                        break;
                    case Cue.Glitch:
                        float pulse=1-t*1.65f;
                        float digital=Mathf.Floor((23-t*18)*4)*14;
                        sample=(.12f*Mathf.Sign(Mathf.Sin(phase*digital))+.09f*high)*
                            Mathf.Clamp01(pulse)*(i%1700<870?1:.13f)
                            +.45f*Mathf.Sin(phase*(166-81*t))*Mathf.Exp(-t*9);
                        break;
                    case Cue.Volley:
                        float burst=time%.064f;
                        sample=(low*1.9f+high*.17f+.39f*Mathf.Sin(2*Mathf.PI*burst*(175-1840*burst)))*
                            Mathf.Exp(-burst*59-t*6)+low*.67f*Mathf.Exp(-t*4);
                        break;
                    case Cue.Shield:
                    case Cue.Spark:
                        float hz=id==Cue.Spark ? 1563:968;
                        sample=(.19f*Mathf.Sin(phase*(hz+72*t))+.098f*Mathf.Sin(phase*hz*1.424f)
                             +low*.25f)*Mathf.Exp(-t*5);
                        break;
                    case Cue.Bell:
                    case Cue.Open:
                        float freq=id==Cue.Bell ? 186 : 319;
                        sample=(.34f*Mathf.Sin(phase*freq)+.18f*Mathf.Sin(phase*freq*2.104f)+
                            .088f*Mathf.Sin(phase*freq*4.41f)*Mathf.Exp(-t*9))*Mathf.Exp(-t*4.1f)
                            +low*Mathf.Exp(-t*15);
                        break;
                    default:
                        float mass=id==Cue.Hit ? 127 : 88;
                        sample=(low*1.4f+.61f*Mathf.Sin(phase*(mass-51*t)))*Mathf.Exp(-t*7)
                               +high*.37f*Mathf.Exp(-t*24);
                        if(id==Cue.Break) sample+=high*.15f*Mathf.Max(0,Mathf.Sin(phase*13))*Mathf.Exp(-t*4);
                        break;
                }
                samples[i]=Mathf.Clamp(sample,-.94f,.94f)*Mathf.Clamp01(time*480)*Mathf.Clamp01((1-t)*40);
            }
            AudioClip clip=Own(AudioClip.Create(id.ToString(),samples.Length,1,sampleRate,false));
            clip.SetData(samples,0);
            return clip;
        }
    }
}
