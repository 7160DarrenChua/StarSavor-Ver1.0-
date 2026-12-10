using System.Collections;
using System.Collections.Generic;
using UnityEngine;
namespace AirBattle
{

    public class EnemyPlane : MonoBehaviour
    {
        public GameObject m_Explosion;

        [HideInInspector]
        public Vector3 m_MoveTargetPosition;

        bool dead = false;
        // Start is called before the first frame update
        void Start()
        {
            GameControl.m_Current.m_MaxTargetCount++;
            m_MoveTargetPosition = new Vector3(Random.Range(-300, 300), 50f, Random.Range(-300, 300));
        }

        // Update is called once per frame
        void Update()
        {
            if (!dead)
            {
                Vector3 dir = m_MoveTargetPosition - transform.position;
                dir.y = 0;
                float dis = dir.magnitude;
                dir.Normalize();
                transform.rotation = Quaternion.Lerp(transform.rotation, Quaternion.LookRotation(dir), 2 * Time.deltaTime);
                transform.position += 15 * Time.deltaTime * transform.forward;
                transform.position += 4 * Time.deltaTime * Mathf.Sin(3 * Time.time) * Vector3.up;
                //transform.rotation = Quaternion.Euler(0, 0, 10 * Mathf.Sin(1 * Time.time));


                if (dis <= 10)
                {
                    m_MoveTargetPosition = new Vector3(Random.Range(-300, 300), 50f, Random.Range(-300, 300));
                }

                if (GetComponent<DamageControl>().IsDead)
                {
                    GameObject obj = Instantiate(m_Explosion);
                    obj.transform.position = transform.position;
                    obj.transform.localScale = 3 * Vector3.one;

                    GameControl.m_Current.m_TargetDestroyedCount++;
                    dead = true;
                    GetComponent<Collider>().enabled = false;
                    Destroy(gameObject);
                }
            }
        }
    }
}