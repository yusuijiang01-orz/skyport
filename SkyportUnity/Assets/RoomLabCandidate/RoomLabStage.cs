using UnityEngine;
// References the native merchant residence assets from the actual game scene.
public sealed class RoomLabStage : MonoBehaviour {
 public GameObject roomPrefab;public Shader postShader,characterShader; public bool ready; public Vector3 localPlayer;public int cameraMode=3;public float fps; private float frames,elapsed;
 void Update(){if(!ready)return;frames++;elapsed+=Time.unscaledDeltaTime;if(elapsed>=1){fps=frames/elapsed;elapsed=frames=0;}}
 public string Status(){return $"{localPlayer.x:F3},{localPlayer.y:F3},{localPlayer.z:F3};mode={cameraMode};fps={fps:F1};ready={ready}";}
}
