using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;


public class Raycast : MonoBehaviour
{
    public static Raycast rc;

    // How far away, and how far to the side, something may be to turn into it.
    private const float PropReach = 4.5f;
    private const float PropAngle = 60f;
    private readonly Collider[] nearby = new Collider[128];

    Vector3 height = new Vector3(0, 0.2f, 0);
    bool n_reset = false;
    Behaviour n_halo = null;
    bool p_reset = false;
    Behaviour p_halo = null;
    private bool isBtnDown = false;
    private bool isDust = false;
    private bool is_cursing = false;
    private GameObject curse_house = null;
    Color trans_white = new Color(1f, 1f, 1f, 0.3f);
    bool bat_hit = false;
    public GameObject playerMeshEntity;
    public GameObject playerPropMeshEntity;
    public Slider slider;
    public GameObject tree_animation;
    private MeshFilter playerPropMesh;
    private Renderer playerPropRenderer;
    private SkinnedMeshRenderer playerMesh;
    public GameObject cameraRoot;
    public GameObject final, curse_bar;
    public bool changeBack;
    public bool swapToProp;
    public bool proped = false;
    float prop_back_cool = 0f, distance, curse_gauge, curse_time = 0;
    string mesh_name;
    int mesh_num;
    bool prop_cool = false;
    public bool sturnable = false;
    public GameObject npc = null;

    CurseManage curse = null;
    PlayerAlart pa = null;

    public AudioClip hideOnProp, cancelHideOnProp;
    private AudioSource propAudio;
    private progressLiquid curseLiquid;

    /// <summary>True while pressing the interaction button would do something.</summary>
    public bool CanInteract { get; private set; }
    /// <summary>True while a dust storm can be started.</summary>
    public bool DustReady => mobileClient.cl.getDustStrom() == 0 && !RadialProgress_dust.rp.isProgress();

    // Start is called before the first frame update
    void Start()
    {
        if (rc && rc != this)
            Destroy(this);
        else
            rc = this;

        playerMesh = playerMeshEntity.GetComponent<SkinnedMeshRenderer>();
        playerPropMesh = playerPropMeshEntity.GetComponent<MeshFilter>();
        playerPropRenderer = playerPropMeshEntity.GetComponent<Renderer>();

        propAudio = GetComponent<AudioSource>();

        distance = Vector3.Distance(gameObject.transform.position, final.transform.position);
        curseLiquid = curse_bar.GetComponent<progressLiquid>();
        curse_gauge = curseLiquid.getLevel();
    }

    // Update is called once per frame
    void Update()
    {
        if (curse_gauge >= 99)
            tree_animation.SetActive(true);
        //Debug.Log("sturnable : " + sturnable);
        if (Input.GetKeyDown("o"))
        {
            KkaebiReveal.Show(this);
        }
        if (Input.GetKeyDown("p"))
        {
            KkaebiReveal.Hide(this);
        }

        Dance();
        dust_storm();
        //Debug.Log("sturnable : " + sturnable);
    }


    public void Dance()
    {
        distance = Vector3.Distance(gameObject.transform.position, final.transform.position);
        curse_gauge = curseLiquid.getLevel();
        prop_cool = RadialProgress_Mobile.rp.isProgress();
        CanInteract = false;
        if (!proped)
        {
            Collider prop = FindProp();
            if (prop != null || sturnable || is_cursing || distance <= 3)
            {
                Debug.DrawRay(gameObject.transform.position + height, gameObject.transform.forward * 1000, Color.red);
                if (distance <= 3)
                {
                    if (slider.gameObject.activeSelf)
                        slider.gameObject.SetActive(false);
                    if (p_halo != null)
                    {
                        p_halo.enabled = false;
                        p_reset = false;
                    }

                    if (n_reset)
                    {
                        n_halo.enabled = false;
                        n_reset = false;
                        if (pa != null)
                            pa.sturning = false;
                    }
                    slider.gameObject.SetActive(true);
                    curse_time += Time.deltaTime;
                    slider.value = ((curse_time + curse_gauge)*100)/105;
                    if (curse_time + curse_gauge >= 105)
                    {
                        curseLiquid.setLevel(105);
                    }

                }
                else if (is_cursing) //�ǹ� ����
                {
                    curse_time = 0;
                    return;
                }
                else if (sturnable) // npc ����
                {
                    if (slider.gameObject.activeSelf)
                        slider.gameObject.SetActive(false);
                    curse_time = 0;

                    if (pa != null)
                        pa.sturning = false;

                    if (n_halo != null)
                    {
                        n_halo.enabled = false;
                        n_reset = false;
                    }

                    if (p_reset)
                    {
                        p_halo.enabled = false;
                        p_reset = false;
                    }

                    pa = npc.GetComponent<PlayerAlart>();
                    slider.gameObject.SetActive(true);
                    slider.value = pa.sturn_time / 0.8f * 100;
                    n_halo = (Behaviour)npc.GetComponent("Halo");
                    n_halo.enabled = true;
                    n_reset = true;
                    CanInteract = true;
                    if (Input.GetKey("q") || isBtnDown)
                    {
                        pa.sturning = true;
                    }
                }
                else if (prop != null)
                {
                    if (slider.gameObject.activeSelf)
                        slider.gameObject.SetActive(false);
                    curse_time = 0;
                    if (p_halo != null)
                    {
                        p_halo.enabled = false;
                        p_reset = false;
                    }

                    if (n_reset)
                    {
                        n_halo.enabled = false;
                        n_reset = false;
                        if (pa != null)
                            pa.sturning = false;
                    }
                    {
                        p_halo = (Behaviour)prop.GetComponent("Halo");
                        p_halo.enabled = true;
                        p_reset = true;
                        mesh_name = PropName(prop);
                        CanInteract = !prop_cool;

                        // prop ����
                        if ((Input.GetKeyDown("q") || isBtnDown) && !prop_cool)
                        {
                            propAudio.clip = hideOnProp;
                            propAudio.Play();
                            if (mesh_name == "ChoppingBlock_01 Instance")
                            {
                                mesh_num = 1;
                            }
                            else if (mesh_name == "FireWoodPile_01 Instance")
                            {
                                mesh_num = 2;
                            }
                            else if (mesh_name == "WheelBarrow_01 Instance")
                            {
                                mesh_num = 3;
                            }
                            else if (mesh_name == "Trough_01 Instance")
                            {
                                mesh_num = 4;
                            }
                            else if (mesh_name == "Box_ Instance")
                            {
                                mesh_num = 5;
                            }
                            else if (mesh_name == "BoxC_ Instance")
                            {
                                mesh_num = 6;
                            }
                            else if (mesh_name == "Ghamhany_ Instance")
                            {
                                mesh_num = 7;
                            }
                            mobileClient.cl.setProp(mesh_num);

                            // Debug.Log("mesh_name : " + mesh_num);
                            ChangeModelAttempt(prop.gameObject);
                            proped = true;
                        }
                    }
                    return;
                }
                else
                {
                    if (slider.gameObject.activeSelf)
                        slider.gameObject.SetActive(false);
                    curse_time = 0;

                    if (n_reset)
                    {
                        n_halo.enabled = false;
                        n_reset = false;
                        if (pa != null)
                            pa.sturning = false;
                    }
                    if (p_reset)
                    {
                        p_halo.enabled = false;
                        p_reset = false;
                    }
                }
            }
            else
            {
                if (slider.gameObject.activeSelf)
                    slider.gameObject.SetActive(false);
                curse_time = 0;
                if (n_reset)
                {
                    n_halo.enabled = false;
                    n_reset = false;
                }
                if (p_reset)
                {
                    p_halo.enabled = false;
                    p_reset = false;
                }
                if (curse != null)
                    curse.cursing = false;
                if (pa != null)
                    pa.sturning = false;
            }
        }
        else
        {
            if (slider.gameObject.activeSelf)
                slider.gameObject.SetActive(false);
            // Debug.Log("prop true");

            if (n_reset)
            {
                n_halo.enabled = false;
                n_reset = false;
                if (pa != null)
                    pa.sturning = false;
            }
            if (p_reset)
            {
                p_halo.enabled = false;
                p_reset = false;
            }

            prop_back_cool += Time.deltaTime;
            CanInteract = prop_back_cool >= 3f;

            if (Input.GetKeyDown("q") || isBtnDown)
            {

                if (prop_back_cool >= 3f)
                {
                    prop_back_cool = 0f;
                    propAudio.clip = cancelHideOnProp;
                    propAudio.Play();
                    RadialProgress_Mobile.rp.startProgress();
                    // Debug.Log("model swap");
                    mobileClient.cl.setProp(0);
                    ModelSwap();
                    proped = false;
                }

            }
        }

    }

    /// <summary>The prop straight ahead, or else the one closest to that direction with nothing in between.</summary>
    private Collider FindProp()
    {
        Vector3 eye = transform.position + height;
        // Triggers are ignored: the box in front of Kkaebi that finds villagers would hide every prop behind it.
        if (Physics.Raycast(eye, transform.forward, out RaycastHit ahead, PropReach, Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore) && ahead.collider.CompareTag("Prop"))
            return ahead.collider;

        Collider best = null;
        float bestAngle = PropAngle;
        int count = Physics.OverlapSphereNonAlloc(eye, PropReach, nearby, Physics.DefaultRaycastLayers,
            QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++)
        {
            if (!nearby[i].CompareTag("Prop"))
                continue;
            Vector3 center = nearby[i].bounds.center;
            Vector3 direction = center - eye;
            direction.y = 0f;
            float angle = Vector3.Angle(transform.forward, direction);
            if (angle >= bestAngle)
                continue;
            if (Physics.Linecast(eye, center, out RaycastHit between, Physics.DefaultRaycastLayers,
                    QueryTriggerInteraction.Ignore) && !between.collider.CompareTag("Prop"))
                continue;
            best = nearby[i];
            bestAngle = angle;
        }
        return best;
    }

    // sharedMesh, because MeshFilter.mesh would create a copy of the mesh
    private static string PropName(Collider prop)
    {
        string meshName = prop.GetComponent<MeshFilter>().sharedMesh.name;
        return meshName.EndsWith(" Instance") ? meshName : meshName + " Instance";
    }

    public void ChangeModelAttempt(GameObject prop)
    {
        GameObject gameObjectHit;
        playerPropMesh.gameObject.SetActive(true);
        //Debug.Log("Raycast hit Prop");
        gameObjectHit = prop;
        playerPropMesh.sharedMesh = gameObjectHit.GetComponent<MeshFilter>().sharedMesh;
        Renderer hitPropMat = gameObjectHit.GetComponent<Renderer>();
        playerPropRenderer.sharedMaterial = hitPropMat.sharedMaterial;

        playerMesh.gameObject.SetActive(false);
        swapToProp = true;
    }
    public void ModelSwap()
    {
        playerPropMesh.gameObject.SetActive(false);
        playerMesh.gameObject.SetActive(true);
        playerMesh.transform.localScale = new Vector3(1f, 1f, 1f);
        changeBack = false;
    }

    public void dust_storm()
    {
        // The dust button, or shaking the phone.
        bool wanted = Input.GetKeyDown("e") | isDust | Accelerometer.acc.isShaked();
        isDust = false;

        if (wanted && DustReady)
        {
            Vibration.Vibrate(300);
            // Debug.Log("dust on");
            mobileClient.cl.setDustStrom(1);
        }
        else if (Input.GetKeyDown("r"))
        {
            // Debug.Log("dust off");
            mobileClient.cl.setDustStrom(0);
        }
    }

    public void btndown(bool b)
    {
        isBtnDown = b;
    }

    public void dust(bool b)
    {
        isDust = b;
    }

    public void prop()
    {
        bat_hit = true;
    }

    public void not_prop()
    {
        bat_hit = false;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!bat_hit)
        {
            //Debug.Log("triggerEnter");
            curse_house = other.gameObject;
            if (other.gameObject.tag == "Interactive")
            {
                is_cursing = true;
                if (slider.gameObject.activeSelf)
                    slider.gameObject.SetActive(false);
                if (curse != null)
                    curse.cursing = false;

                if (n_reset)
                {
                    n_halo.enabled = false;
                    n_reset = false;
                    if (pa != null)
                        pa.sturning = false;
                }
                if (p_reset)
                {
                    p_halo.enabled = false;
                    p_reset = false;
                }

                //other.gameObject.GetComponent<Renderer>().material.SetColor("_Color", trans_white);
                curse = curse_house.GetComponent<CurseManage>();
                slider.gameObject.SetActive(true);
            }
        }
    }
    private void OnTriggerStay(Collider other)
    {
        if (!bat_hit)
        {
            if (other.gameObject.tag == "Interactive")
            {

                curse.cursing = true;
                slider.value = curse.curse_time / 15 * 100;
            }
        }
        else
        {
            if (other.gameObject.tag == "Interactive")
            {

                curse.cursing = true;
                slider.value = curse.curse_time / 15 * 100;
            }
        }
    }
    private void OnTriggerExit(Collider other)
    {
        if (other.gameObject.tag == "Interactive")
        {
            curse.cursing = false;
            //other.gameObject.GetComponent<Renderer>().material.SetColor("_Color", Color.clear);
            is_cursing = false;
            curse_house = null;
            curse = null;
        }
    }
}
