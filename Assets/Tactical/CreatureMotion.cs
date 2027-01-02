using System;
using System.Linq;
using UnityEngine;

namespace Tactical
{
    // Temporary procedural gait for the imported, unanimated bestiary rigs.
    public sealed class CreatureMotion : MonoBehaviour
    {
        Transform[] joints;
        Quaternion[] rest;
        float offset;
        public bool moving;
        void Awake()
        {
            offset=UnityEngine.Random.Range(0f,6.28f);
            joints=GetComponentsInChildren<Transform>(true).Where(t=>
                t.GetComponent<Renderer>()==null && (t.name.IndexOf("Patte",StringComparison.OrdinalIgnoreCase)>=0 ||
                t.name.IndexOf("Bras",StringComparison.OrdinalIgnoreCase)>=0 ||
                t.name.IndexOf("Jambe",StringComparison.OrdinalIgnoreCase)>=0 ||
                t.name.IndexOf("Anneau",StringComparison.OrdinalIgnoreCase)>=0)).ToArray();
            rest=joints.Select(t=>t.localRotation).ToArray();
        }
        void LateUpdate()
        {
            float amplitude=moving ? 17f : 2f;
            for (int i=0;i<joints.Length;i++)
                if (joints[i]) joints[i].localRotation=rest[i]*Quaternion.Euler(Mathf.Sin(Time.time*(moving ? 11f : 2f)+offset+i*2f)*amplitude,0,0);
        }
    }
}
