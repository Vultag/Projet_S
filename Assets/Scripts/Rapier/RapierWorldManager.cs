using System;
using System.Collections.Generic;
using Unity.Collections;
using UnityEngine;
using UnityEngine.UIElements;

public class RapierWorldManager : MonoBehaviour
{
    //IntPtr rapierWorldPtr;

    public static RapierWorld RapierWorldInstance;

    private void Awake()
    {
        Physics2D.simulationMode = SimulationMode2D.Script;
        RapierWorldInstance = new RapierWorld();
        Debug.Log("create world");
        RapierWorldInstance.Create_world();

    }
    private void FixedUpdate()
    {
        if(RapierWorldInstance!= null)
            RapierWorldInstance.UpdateTransforms();

    }


    private void OnDisable()
    {
        DestroyWorld();
    }

    public static void DestroyWorld()
    {
        if (RapierWorldInstance != null)
        {
            RapierWorldInstance.Destory_world();
            RapierWorldInstance = null;
        }
    }



}
