using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class VRFlare : MonoBehaviour
{
    public GameObject vrFlare;
    public GameObject positionPlaceHolder;
    private bool landed;

    void Start()
    {
        // A flare that never hits anything must not stay around forever.
        Destroy(gameObject, 20f);

       
        var physicsMotion = GetComponentInChildren<RFX4_PhysicsMotion>(true);
        if (physicsMotion != null) physicsMotion.CollisionEnter += CollisionEnter;

        var raycastCollision = GetComponentInChildren<RFX4_RaycastCollision>(true);
        if (raycastCollision != null) raycastCollision.CollisionEnter += CollisionEnter;
    }

    private void CollisionEnter(object sender, RFX4_PhysicsMotion.RFX4_CollisionInfo e)
    {
        
        // Raised once per contact point, but a flare lands only once.
        if (landed)
            return;
        landed = true;

        positionPlaceHolder.transform.position = e.HitPoint;
        Instantiate(vrFlare, positionPlaceHolder.transform.position, Quaternion.identity);
        vrClient.cl.setIsFlare(1);
        Invoke("DelayMessage", 0.5f);

    }
    private void DelayMessage()
    {
        vrClient.cl.setIsFlare(0);
    }
}
