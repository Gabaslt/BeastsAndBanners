using UnityEngine;
namespace BeastsAndBanners.Audio
{
    public sealed class AudioDirector:MonoBehaviour
    {
        AudioSource music,sfx;AudioClip tap,confirm,march,battle;
        const string Preference="bnb_sound_enabled";
        public bool Enabled{get;private set;}
        void Awake(){
            Enabled=PlayerPrefs.GetInt(Preference,1)==1;
            music=gameObject.AddComponent<AudioSource>();music.playOnAwake=false;music.loop=true;music.spatialBlend=0;music.volume=.38f;
            sfx=gameObject.AddComponent<AudioSource>();sfx.playOnAwake=false;sfx.spatialBlend=0;sfx.volume=.6f;
            music.clip=Resources.Load<AudioClip>("Audio/frontier_theme");tap=Resources.Load<AudioClip>("Audio/tap");confirm=Resources.Load<AudioClip>("Audio/confirm");
            march=Resources.Load<AudioClip>("Audio/march");battle=Resources.Load<AudioClip>("Audio/battle_round");
            Apply();
        }
        void Apply(){music.mute=!Enabled;sfx.mute=!Enabled;if(Enabled&&music.clip!=null&&!music.isPlaying)music.Play();else if(!Enabled&&music.isPlaying)music.Pause();}
        public void Toggle(){Enabled=!Enabled;PlayerPrefs.SetInt(Preference,Enabled?1:0);PlayerPrefs.Save();Apply();}
        public void Tap(){Play(tap);}
        public void Confirm(){Play(confirm);}
        public void March(){Play(march);}
        public void Round(){Play(battle);}
        void Play(AudioClip clip){if(Enabled&&clip!=null)sfx.PlayOneShot(clip);}
    }
}
