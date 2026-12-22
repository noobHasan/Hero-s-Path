using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine; using UnityEngine.AI; using System.Linq;
// Checks that every treasure spot and power-up can be reached on foot and is not inside a wall
public static class FinaleProbe {
  [MenuItem("Hero's Path/Check Reachable")] public static void Run(){
    EditorSceneManager.OpenScene("Assets/Scenes/Gameplay.unity"); Physics.SyncTransforms();
    var pl=Object.FindFirstObjectByType<PlayerController>(); NavMesh.SamplePosition(pl.transform.position,out var a,5,NavMesh.AllAreas); int bad=0,n=0;
    foreach(var t in Object.FindFirstObjectByType<TreasureManager>().spawnPoints.Concat(Object.FindObjectsByType<PowerUp>(FindObjectsSortMode.None).Select(p=>p.transform))){ n++; var path=new NavMeshPath(); bool near=NavMesh.SamplePosition(t.position,out var h,2f,NavMesh.AllAreas);
      bool ok=near&&NavMesh.CalculatePath(a.position,h.position,NavMesh.AllAreas,path)&&path.status==NavMeshPathStatus.PathComplete; bool roof=Physics.Raycast(t.position+Vector3.up*1.5f,Vector3.up,out var r,60,~0,QueryTriggerInteraction.Ignore);
      var walls=path.corners.Zip(path.corners.Skip(1),(p,q)=>Physics.Linecast(p+Vector3.up*.9f,q+Vector3.up*.9f,out var w,~0,QueryTriggerInteraction.Ignore)?w.collider.name:null).Where(x=>x!=null).Distinct();
      if(!ok) bad++; Debug.Log($"HEROPATH {(ok?"ok":"BAD")} {n:00} {t.name} {t.position:F1} roof={(roof?r.collider.name:"-")} through={string.Join("/",walls)}"); }
    Debug.Log($"HEROPATH reach total {n} bad {bad}"); } }
