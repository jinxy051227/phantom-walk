using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;

namespace PhantomWalk {
    // A seated, head-only prototype. No leg tracking or simulated camera rotation.
    public class WalkLab : MonoBehaviour {
        const float Duration=12f, Interval=.6f, FirstStep=.12f, Speed=.55f, Dwell=1.0f;
        readonly string[] questions={"I felt that I was walking.","My body felt heavy.","Walking felt effortful.","My legs felt as if supporting my weight.","I felt weight shifting between my feet.","Slope: downhill (1) to uphill (7).","I felt discomfort / motion sickness."};
        readonly string[] conditions={"neutral_flat","neutral_up","neutral_down","bright_flat","bright_up","bright_down","dark_flat","dark_up","dark_down","silent"};
        enum State {Ready, Running, Rating, Finished, Aborted}
        State state=State.Ready;
        Transform rig, head, leftFoot, rightFoot, menu;
        Transform[] legs = new Transform[4];
        Camera cam; AudioSource audio; TextMesh hud;
        readonly List<Choice> choices=new List<Choice>();
        Choice hovered; float dwell, upTime; double startDsp; Vector3 runOrigin;
        int trial, question; int[] ratings; string[] order; string session; int seed;
        bool tracking, initialized, calibrated, requireRelease, wasXR; float lastYaw; Vector3 originPose;
        class Choice { public Transform transform; public Action action; public TextMesh label; }
        void Start() {
            Application.runInBackground=false; Screen.sleepTimeout=SleepTimeout.NeverSleep;
            seed=Guid.NewGuid().GetHashCode(); session=Guid.NewGuid().ToString("N");
            order=(string[])conditions.Clone(); var r=new System.Random(seed);
            for(int i=order.Length-1;i>0;i--){int j=r.Next(i+1); string s=order[i];order[i]=order[j];order[j]=s;}
            rig=new GameObject("Locomotion rig").transform;
            head=new GameObject("Tracked head").transform; head.SetParent(rig,false);
            head.localPosition=new Vector3(0,1.65f,0);
            cam=head.gameObject.AddComponent<Camera>(); cam.nearClipPlane=.06f;cam.farClipPlane=85;cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=new Color(.55f,.72f,.81f);
            head.gameObject.AddComponent<AudioListener>();
            audio=head.gameObject.AddComponent<AudioSource>();audio.playOnAwake=false;audio.spatialBlend=0;audio.volume=.55f;
            var subs=new List<XRInputSubsystem>();SubsystemManager.GetInstances(subs);foreach(var sub in subs) if(sub.running) sub.TrySetTrackingOriginMode(TrackingOriginModeFlags.Device);
            BuildWorld();
            hud=MakeText("HUD",head,new Vector3(0,-.26f,1.1f),.028f); hud.color=Color.white;
            initialized=true; UpdatePose(); ShowReady();
            Application.onBeforeRender+=UpdatePose;
        }
        void OnDestroy(){Application.onBeforeRender-=UpdatePose;Screen.sleepTimeout=SleepTimeout.SystemSetting;}
        Material Mat(Color c){ var template=Resources.Load<Material>("PhantomWalk/WorldMaterial"); var shader=Shader.Find("Standard"); if(shader==null) shader=Shader.Find("Unlit/Color"); var m=template!=null?new Material(template):new Material(shader);m.color=c;return m; }
        GameObject Shape(PrimitiveType type,string name,Vector3 pos,Vector3 scale,Material mat,Transform parent=null){var o=GameObject.CreatePrimitive(type);o.name=name;if(parent!=null)o.transform.SetParent(parent,false);o.transform.localPosition=pos;o.transform.localScale=scale;o.GetComponent<Renderer>().sharedMaterial=mat;var col=o.GetComponent<Collider>();if(col!=null)Destroy(col);return o;}
        void BuildWorld(){
            var ground=Mat(new Color(.32f,.43f,.39f));var road=Mat(new Color(.43f,.47f,.49f));var marker=Mat(new Color(.82f,.83f,.77f));var pillar=Mat(new Color(.24f,.33f,.36f));var shoe=Mat(new Color(.11f,.19f,.27f));
            Shape(PrimitiveType.Cube,"Ground",new Vector3(0,-.14f,35),new Vector3(70,.2f,110),ground);
            Shape(PrimitiveType.Cube,"Level path",new Vector3(0,-.035f,35),new Vector3(3,.06f,110),road);
            for(int i=-2;i<42;i++){float z=i*2;Shape(PrimitiveType.Cube,"Path stripe",new Vector3(0,.002f,z),new Vector3(.07f,.008f,.6f),marker);foreach(int side in new[]{-1,1})Shape(PrimitiveType.Cube,"Landmark",new Vector3(side*2.8f,1,z),new Vector3(.22f,2,.22f),pillar);}
            var light=new GameObject("Daylight").AddComponent<Light>();light.type=LightType.Directional;light.intensity=1.1f;light.transform.rotation=Quaternion.Euler(45,-30,0);RenderSettings.ambientLight=new Color(.55f,.55f,.55f);
            leftFoot=Shape(PrimitiveType.Cube,"Left virtual shoe",new Vector3(-.14f,.08f,.1f),new Vector3(.13f,.13f,.29f),shoe,rig).transform;
            rightFoot=Shape(PrimitiveType.Cube,"Right virtual shoe",new Vector3(.14f,.08f,.1f),new Vector3(.13f,.13f,.29f),shoe,rig).transform;
            for(int i=0;i<4;i++)legs[i]=Shape(PrimitiveType.Capsule,"Virtual leg "+i,Vector3.zero,Vector3.one,shoe,rig).transform;
            UpdateLegs();
        }
        TextMesh MakeText(string name,Transform parent,Vector3 pos,float size){var obj=new GameObject(name);obj.transform.SetParent(parent,false);obj.transform.localPosition=pos;var t=obj.AddComponent<TextMesh>();t.fontSize=56;t.characterSize=size;t.anchor=TextAnchor.MiddleCenter;t.alignment=TextAlignment.Center;t.color=Color.white;return t;}
        void UpdatePose(){if(!initialized||head==null)return;var device=InputDevices.GetDeviceAtXRNode(XRNode.Head);bool p=device.TryGetFeatureValue(CommonUsages.devicePosition,out Vector3 pos);bool q=device.TryGetFeatureValue(CommonUsages.deviceRotation,out Quaternion rot);tracking=p&&q;if(tracking){if(!calibrated){originPose=pos;calibrated=true;}head.localPosition=pos-originPose+Vector3.up*1.65f;head.localRotation=rot;} }
        void ClearMenu(){if(menu!=null)Destroy(menu.gameObject);choices.Clear();hovered=null;dwell=0;menu=new GameObject("Gaze menu").transform;Vector3 forward=Vector3.ProjectOnPlane(head.forward,Vector3.up);if(forward.sqrMagnitude<.01f)forward=Vector3.forward;menu.position=head.position+forward.normalized*2f;menu.rotation=Quaternion.LookRotation(forward.normalized,Vector3.up);}
        void ChoiceAt(string label,float x,float y,Action action){var t=MakeText(label,menu,new Vector3(x,y,0),.047f);t.text=label;t.color=new Color(.82f,.94f,1);choices.Add(new Choice{transform=t.transform,action=action,label=t});}
        void Heading(string text){MakeText("Heading",menu,new Vector3(0,.35f,0),.043f).text=text;}
        void ShowReady(){state=State.Ready;ClearMenu();requireRelease=false;Heading("PHANTOM WALK  /  "+(trial+1)+" of "+order.Length+"\nRemain seated. Look at START for 1 second.\nLook UP to stop at any time.");ChoiceAt("START",0,-.03f,Begin);ChoiceAt("END SESSION",0,-.36f,()=>Abort("user_exit"));hud.text="+";}
        void Begin(){
            #if UNITY_ANDROID && !UNITY_EDITOR
            if(!XRSettings.isDeviceActive||!tracking){Abort("no_head_tracking");return;}
#endif
            if(XRSettings.isDeviceActive&&!tracking){Abort("no_head_tracking");return;}
            var clip=Resources.Load<AudioClip>("PhantomWalk/"+order[trial]);if(clip==null){Abort("missing_audio");return;}
            ClearMenu();state=State.Running;hud.text="Look UP to stop";runOrigin=rig.position;wasXR=XRSettings.isDeviceActive;upTime=0;
            audio.clip=clip;startDsp=AudioSettings.dspTime+.25;audio.PlayScheduled(startDsp);
        }
        void Update(){if(!initialized)return;UpdatePose();
#if (UNITY_EDITOR || UNITY_STANDALONE) && ENABLE_LEGACY_INPUT_MANAGER
            if(!XRSettings.isDeviceActive){if(Input.GetKey(KeyCode.LeftArrow))lastYaw-=45*Time.deltaTime;if(Input.GetKey(KeyCode.RightArrow))lastYaw+=45*Time.deltaTime;float pitch=Input.GetKey(KeyCode.UpArrow)?-45:Input.GetKey(KeyCode.DownArrow)?35:0;head.localRotation=Quaternion.Euler(pitch,lastYaw,0);if(Input.GetKeyDown(KeyCode.Escape)){Abort("keyboard_stop");return;}if(state==State.Ready&&Input.GetKeyDown(KeyCode.Return)){Begin();return;}if(state==State.Rating){for(int i=1;i<=7;i++)if(Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha0+i))){Rate(i);return;}}}
#endif
            if(state==State.Running){if(wasXR&&(!XRSettings.isDeviceActive||!tracking)){Abort("tracking_lost");return;}upTime=Vector3.Dot(head.forward,Vector3.up)>.58f?upTime+Time.unscaledDeltaTime:0;if(upTime>=.7f){Abort("gaze_stop");return;}
                float t=(float)(AudioSettings.dspTime-startDsp);if(t<0)return;if(t>=Duration){audio.Stop();leftFoot.localPosition=new Vector3(-.14f,.08f,.1f);rightFoot.localPosition=new Vector3(.14f,.08f,.1f);UpdateLegs();ratings=new int[questions.Length];question=0;ShowRating();return;}
                rig.position=runOrigin+Vector3.forward*(t*Speed);float phase=(t-FirstStep)/(Interval*2);MoveFoot(leftFoot,phase,-.14f);MoveFoot(rightFoot,phase+.5f,.14f);UpdateLegs();return;}
            Choice best=null;float angle=4.5f;foreach(var c in choices){float a=Vector3.Angle(head.forward,c.transform.position-head.position);if(a<angle){angle=a;best=c;}c.label.color=new Color(.82f,.94f,1);}
            if(requireRelease){if(best==null)requireRelease=false;else {hud.text="Look away, then select";return;}}
            if(best!=hovered){hovered=best;dwell=0;}if(best!=null){best.label.color=Color.yellow;dwell+=Time.unscaledDeltaTime;hud.text="+  "+Mathf.RoundToInt(Mathf.Clamp01(dwell/Dwell)*100)+"%";if(dwell>=Dwell){var action=best.action;hovered=null;dwell=0;action();}}else hud.text="+";
        }
        void MoveFoot(Transform foot,float phase,float x){float p=Mathf.Repeat(phase,1);float travel=Speed*Interval;float z=p<.5f?Mathf.Lerp(travel/2,-travel/2,p*2):Mathf.Lerp(-travel/2,travel/2,(p-.5f)*2);float lift=p<.5f?0:Mathf.Sin((p-.5f)*2*Mathf.PI)*.12f;foot.localPosition=new Vector3(x,.08f+lift,z+.12f);}
        void UpdateLegs(){for(int i=0;i<2;i++){var foot=(i==0?leftFoot:rightFoot).localPosition;var hip=new Vector3(i==0?-.14f:.14f,.92f,-.06f);var knee=(foot+hip)*.5f+Vector3.forward*.12f;Segment(legs[i*2],hip,knee);Segment(legs[i*2+1],knee,foot);}}
        void Segment(Transform segment,Vector3 a,Vector3 b){segment.localPosition=(a+b)*.5f;segment.localRotation=Quaternion.FromToRotation(Vector3.up,b-a);segment.localScale=new Vector3(.13f,Vector3.Distance(a,b)*.5f,.13f);}
        void ShowRating(){state=State.Rating;ClearMenu();requireRelease=true;Heading(questions[question]+"\n1 = not at all / 7 = very much\n(slope: 1 downhill / 7 uphill)");for(int i=1;i<=7;i++){int value=i;ChoiceAt(i.ToString(),(i-4)*.28f,-.06f,()=>Rate(value));}ChoiceAt("STOP",0,-.4f,()=>Abort("user_stop_rating"));}
        void Rate(int value){ratings[question++]=value;if(question<questions.Length){ShowRating();return;}Write("completed",ratings);if(ratings[6]>=4){Abort("discomfort_threshold",false);return;}trial++;if(trial>=order.Length){state=State.Finished;ClearMenu();Heading("Session complete.\nYou may remove the headset.");}else ShowReady();}
        void Abort(string reason,bool log=true){if(!initialized||state==State.Aborted||state==State.Finished)return;audio.Stop();if(log)Write(reason,null);state=State.Aborted;ClearMenu();Heading("Session stopped.\nRemain seated. Remove the headset when ready.");}
        void Write(string status,int[] data){try{string dir=Path.Combine(Application.persistentDataPath,"PhantomWalk");Directory.CreateDirectory(dir);string path=Path.Combine(dir,session+".csv");if(!File.Exists(path))File.WriteAllText(path,"session,seed,trial,condition,status,walking,heavy,effort,load,shift,slope,discomfort\n");string[] values=new string[7];for(int i=0;i<7;i++)values[i]=data==null?"":data[i].ToString();File.AppendAllText(path,$"{session},{seed},{trial+1},{order[Mathf.Min(trial,order.Length-1)]},{status},{string.Join(",",values)}\n");Debug.Log("Phantom Walk log: "+path);}catch(Exception e){Debug.LogError(e);}}
        void OnApplicationPause(bool pause){if(pause&&initialized&&state==State.Running)Abort("application_paused");}
        void OnApplicationFocus(bool focus){if(!focus&&initialized&&state==State.Running)Abort("focus_lost");}
    }
}
