using UnityEngine;
[RequireComponent(typeof(Camera))] public sealed class RoomLabPostEffect : MonoBehaviour {
 public Shader sourceShader; public float exposure=1.35f,ao=.7f,radius=.23f; private Material material;private bool lite;public bool edgeAA;
 void OnEnable(){if(!sourceShader)sourceShader=Shader.Find("Hidden/RoomLabFilmAO");if(sourceShader&&sourceShader.isSupported)material=new Material(sourceShader);}
 public void SetLite(bool value){lite=value;if(!lite){GetComponent<Camera>().depthTextureMode|=DepthTextureMode.DepthNormals;}}
 void OnRenderImage(RenderTexture src,RenderTexture dst){if(material){material.SetFloat("_Exposure",exposure);material.SetFloat("_AO",ao);material.SetFloat("_Radius",radius);material.SetFloat("_EdgeAA",edgeAA?1:0);Graphics.Blit(src,dst,material,lite?1:0);}else Graphics.Blit(src,dst);}
 void OnDestroy(){if(material)Destroy(material);}
}
