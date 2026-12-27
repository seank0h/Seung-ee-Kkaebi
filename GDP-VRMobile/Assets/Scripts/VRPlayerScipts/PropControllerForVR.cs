using UnityEngine;

/// <summary>Shows the mobile player as Kkaebi or as the prop it is hiding in.</summary>
public class PropControllerForVR : MonoBehaviour
{
    public GameObject playerMeshEntity;
    public GameObject playerPropMeshEntity;
    public GameObject prop1;
    public GameObject prop2;
    public GameObject prop3;
    public GameObject prop4;
    public GameObject prop5;
    public GameObject prop6;
    public GameObject prop7;
    public int propState;

    private GameObject[] props;
    private MeshFilter playerPropMesh;
    private Renderer playerPropRenderer;

    private void Start()
    {
        props = new[] { prop1, prop2, prop3, prop4, prop5, prop6, prop7 };
        playerPropMesh = playerPropMeshEntity.GetComponent<MeshFilter>();
        playerPropRenderer = playerPropMeshEntity.GetComponent<Renderer>();
    }

    private void Update()
    {
        int next = mobile2vr.mobileToVRCl.GetPropState();
        if (next == propState)
            return;
        propState = next;
        ChangePlayerModel();
    }

    public void ChangePlayerModel()
    {
        bool hiding = propState >= 1 && propState <= props.Length;
        if (hiding)
        {
            GameObject prop = props[propState - 1];
            playerPropMesh.sharedMesh = prop.GetComponent<MeshFilter>().sharedMesh;
            playerPropRenderer.sharedMaterial = prop.GetComponent<Renderer>().sharedMaterial;
        }
        playerMeshEntity.SetActive(!hiding);
        playerPropMeshEntity.SetActive(hiding);
    }
}