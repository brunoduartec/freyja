using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Freyja.Prototype;
public static class Freyja198Walk {
 static Gamepad pad; static CaisPlayerController player; static CaisSessionController session; static int idx; static float started,lastCheck; static Vector3 prior; static int stalls; static string path="/tmp/freyja198-walk.txt";
 static Vector2[] pts={new Vector2(-27,-45),new Vector2(-12,-48),new Vector2(-4.5f,-46.5f),new Vector2(-6,-36),new Vector2(-5,-9),new Vector2(2,2),new Vector2(5.5f,5),new Vector2(5.5f,16),new Vector2(5.5f,24),new Vector2(13,29),new Vector2(7,33),new Vector2(11,36.5f),new Vector2(12.5f,42.5f),new Vector2(12,44),new Vector2(10.8f,47),new Vector2(10,50)};
 public static string Main(){ player=UnityEngine.Object.FindFirstObjectByType<CaisPlayerController>(); session=UnityEngine.Object.FindFirstObjectByType<CaisSessionController>(); var ui=UnityEngine.Object.FindFirstObjectByType<IslandInterfacePanels>(); typeof(IslandInterfacePanels).GetMethod("Close",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(ui,new object[]{true}); session.CaptureControl(); pad=InputSystem.AddDevice<Gamepad>(); started=lastCheck=Time.time; prior=player.transform.position; idx=stalls=0; File.WriteAllText(path,"started\n"); EditorApplication.update+=Step; return "walk started"; }
 static void Step(){if(!EditorApplication.isPlaying){Finish("play stopped");return;} var p=player.transform.position; var d=pts[idx]-new Vector2(p.x-400,p.z); if(d.magnitude<1f){idx++;if(idx>=pts.Length){Finish("arrived");return;}d=pts[idx]-new Vector2(p.x-400,p.z);} if(Time.time-lastCheck>=3){float moved=Vector2.Distance(new Vector2(p.x,p.z),new Vector2(prior.x,prior.z));if(moved<0.3f){stalls++;Finish("stalled");return;}prior=p;lastCheck=Time.time;} var target=new Vector3(d.x,0,d.y).normalized;var cam=player.CameraTransform;var forward=Vector3.ProjectOnPlane(cam.forward,Vector3.up).normalized;var right=Vector3.ProjectOnPlane(cam.right,Vector3.up).normalized;var input=new Vector2(Vector3.Dot(target,right),Vector3.Dot(target,forward));InputSystem.QueueStateEvent(pad,new GamepadState{leftStick=input}); if(Time.time-started>120)Finish("timeout"); }
 static void Finish(string result){EditorApplication.update-=Step;if(pad!=null)InputSystem.RemoveDevice(pad); File.WriteAllText(path,$"{result}; seconds={Time.time-started:F1}; waypoint={idx}/{pts.Length}; pos={player.transform.position}; stalls={stalls}; recoveries={session.RecoveryCount}; captured={session.IsCaptured}; modal={session.IsModalOpen}");}
}
