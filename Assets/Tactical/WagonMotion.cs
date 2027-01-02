using System;
using System.Linq;
using UnityEngine;

namespace Tactical
{
    public sealed class WagonMotion : MonoBehaviour
    {
        Transform[] wheels;
        Quaternion[] rest;
        Transform flower;
        Vector3 flowerScale;
        float angle;
        public bool moving;
        void Awake()
        {
            wheels=GetComponentsInChildren<Transform>(true).Where(t=>t.name.StartsWith("Roue",StringComparison.OrdinalIgnoreCase)).ToArray();
            rest=wheels.Select(t=>t.localRotation).ToArray();
            flower=GetComponentsInChildren<Transform>(true).FirstOrDefault(t=>t.name.IndexOf("Fleur",StringComparison.OrdinalIgnoreCase)>=0 && t.GetComponent<Renderer>()==null);
            if (flower) flowerScale=flower.localScale;
        }
        void LateUpdate()
        {
            if (moving) angle+=Time.deltaTime*280;
            for (int i=0;i<wheels.Length;i++) if (wheels[i]) wheels[i].localRotation=rest[i]*Quaternion.AngleAxis(angle,Vector3.forward);
            if (flower) flower.localScale=flowerScale*(1f+.025f*Mathf.Sin(Time.time*2f));
        }
    }
}
