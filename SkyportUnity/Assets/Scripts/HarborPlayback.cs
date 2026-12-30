#if !UNITY_WEBGL || UNITY_EDITOR
using UnityEngine;
using UnityEngine.Networking;
using System.Collections;
using System.IO;

// The Windows player shares the web recordings and event timing.
// All sources are 2D. Stream the long music files and pool the one-shots.
public sealed class HarborPlayback:MonoBehaviour {
 static readonly string[] files={"folio","quay","market","moon","duel","surf","wood","cave","dusk","town","snowlight"};
 readonly AudioSource[] layers=new AudioSource[files.Length],voices=new AudioSource[12];
 readonly AudioClip[] takes=new AudioClip[65];
 int music=1,room=1,mix,index;
 float side;
 AudioSource Voice(bool loop){
  var a=gameObject.AddComponent<AudioSource>();
  a.playOnAwake=false;a.loop=loop;a.spatialBlend=0;a.volume=0;
  return a;
 }
 IEnumerator Start(){
  if(!Object.FindAnyObjectByType<AudioListener>())gameObject.AddComponent<AudioListener>();
  for(int i=0;i<voices.Length;i++)voices[i]=Voice(false);
  for(int i=1;i<layers.Length;i++)layers[i]=Voice(true);
  foreach(int i in new[]{0,1,5,3,2,4,6,9,7,8,10}){
   var path=Path.Combine(Application.streamingAssetsPath,"TideAudio",files[i]+".mp3");
   using var req=UnityWebRequestMultimedia.GetAudioClip(new System.Uri(path).AbsoluteUri,AudioType.MPEG);
   var handler=(DownloadHandlerAudioClip)req.downloadHandler;
   handler.streamAudio=i>0;
   yield return req.SendWebRequest();
   if(req.result!=UnityWebRequest.Result.Success){Debug.LogWarning("Cannot load "+files[i]+" "+req.error);continue;}
   var clip=handler.audioClip;
   if(!clip)continue;
   if(i!=0){clip.name=files[i];layers[i].clip=clip;continue;}
   while(clip.loadState==AudioDataLoadState.Loading)yield return null;
   int n=Mathf.RoundToInt(clip.frequency*.8f);
   var a=new float[clip.samples*clip.channels];
   if(clip.GetData(a,0)){
    for(int j=0;j<takes.Length;j++){
     var slice=new float[n*clip.channels];int start=j*slice.Length;
     if(start>=a.Length)break;
     System.Array.Copy(a,start,slice,0,Mathf.Min(slice.Length,a.Length-start));
     takes[j]=AudioClip.Create("Foley "+j,n,clip.channels,clip.frequency,false);
     takes[j].SetData(slice,0);
    }
   }
   Destroy(clip);
  }
 }
 public void Message(int n){
  if(n>=1000){
   int pos=(n-1000)/100;
   if(pos>=takes.Length||!takes[pos])return;
   var a=voices[(index++)%voices.Length];a.Stop();a.clip=takes[pos];
   a.volume=(n%100)*.006f;a.pitch=1+.048f*Mathf.Sin(index*2.49f);
   side=side>0?-.09f:.09f;a.panStereo=side;
   a.Play();return;
  }
  if(n>=200){mix=n-200;return;}
  room=(n-100)/10;music=n%10;
  // Web score 5 follows the existing music slots. Native slot 5 is surf.
  if(music==5)music=10;
 }
 void Update(){
  for(int i=1;i<layers.Length;i++){
   var a=layers[i];if(!a||!a.clip)continue;
   int bed=room==6?5:room+4;
   float target=i==music?(mix==2?.117f:mix==1?.19f:.32f):i==bed?(room==6?.091f:room==2||room==4?.25f:.50f):0;
   if(target>0&&!a.isPlaying){a.time=0;a.Play();}
   a.volume=Mathf.MoveTowards(a.volume,target,Time.unscaledDeltaTime*(music==4?.46f:.17f));
   if(a.volume==0&&a.isPlaying)a.Stop();
  }
 }
#if UNITY_STANDALONE && DEVELOPMENT_BUILD
 public bool PlayingWinterSong(){
  var a=layers[10];
  return a&&a.clip&&a.clip.name=="snowlight"&&a.isPlaying&&a.volume>.01f&&a.loop&&a.timeSamples>0;
 }
 public string PlaybackState(){
  var state="music="+music+" rate="+AudioSettings.outputSampleRate+" dsp="+AudioSettings.dspTime;
  foreach(var a in layers)if(a&&a.clip)state+=" "+a.clip.name+":"+a.clip.loadState+"/"+a.clip.length+"/"+a.timeSamples+"/"+a.volume+"/"+a.isPlaying;
  return state;
 }
#endif
 void OnDestroy(){
  foreach(var a in takes)if(a)Destroy(a);
  foreach(var a in layers)if(a&&a.clip)Destroy(a.clip);
 }
}
#endif
