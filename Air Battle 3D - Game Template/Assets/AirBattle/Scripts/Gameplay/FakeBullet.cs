using System.Collections;
using System.Collections.Generic;
using UnityEngine;
namespace AirBattle
{

    public class FakeBullet : MonoBehaviour
    {
        public Vector3 Target;
        public Vector3 Origin;
        public float lerp;
        // Start is called before the first frame update
        void Start()
        {
            lerp = 0;
        }

        // Update is called once per frame
        void Update()
        {
            lerp += 5 * Time.deltaTime;
            transform.position = Vector3.Lerp(Origin, Target, lerp);
            transform.forward = Target - Origin;
            if (lerp >= 1)
                Destroy(gameObject);
        }
    }
}
