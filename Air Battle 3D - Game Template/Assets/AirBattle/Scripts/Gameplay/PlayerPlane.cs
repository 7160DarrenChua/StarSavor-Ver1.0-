using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace AirBattle
{

    public class PlayerPlane : MonoBehaviour
    {
        public Vector2 m_Angle = Vector2.zero;
        public Transform m_Base;
        Vector2 m_TurnSpeed = Vector2.zero;

        float m_FireTime = 0;

        public Transform m_CamTransform;
        public GameObject m_ExplodeParticle;

        public GameObject m_BulletPrefab;
        public GameObject m_BulletFirePrefab;
        public Transform[] m_GunPoints;

        public Vector3 m_TargetPoint;
        [SerializeField]
        private Transform m_TargetPointTransform;
        // Start is called before the first frame update
        void Start()
        {
            m_CamTransform.SetParent(null);
        }

        // Update is called once per frame
        void Update()
        {
            float InputX = 0, InputY = 0;

            InputX = -InputControl.m_Main.m_Movement.x;
            InputY = -InputControl.m_Main.m_Movement.y;
           

            m_TurnSpeed.x += 1000 * Time.deltaTime * InputX;
            m_TurnSpeed.y += 300 * Time.deltaTime * InputY;
            m_TurnSpeed -= 4 * Time.deltaTime * m_TurnSpeed;
            m_Angle += Time.deltaTime * m_TurnSpeed;
            m_Angle.x -= 3 * Time.deltaTime * m_Angle.x;
            m_Angle.x = Mathf.Clamp(m_Angle.x, -85, 85);
            m_Angle.y = Mathf.Clamp(m_Angle.y, -80, 80);

            m_Base.localRotation = Quaternion.Euler(-1f * m_Angle.y, 0, m_Angle.x);

            transform.rotation = Quaternion.Euler(0, -0.8f * Time.deltaTime * m_Angle.x, 0) * transform.rotation;
            //transform.position += 25*Time.deltaTime * (transform.forward+new Vector3(0, .005f*m_TurnSpeed.y, 0));
            transform.position += 25 * Time.deltaTime * m_Base.forward;

            Vector3 pos = transform.position;
            pos.y = Mathf.Clamp(pos.y, -10, 200);
            transform.position = pos;

            float range = 300;
            m_TargetPoint = m_CamTransform.position + range * m_CamTransform.forward;
            Ray ray = new Ray(m_CamTransform.position, m_CamTransform.forward);
            RaycastHit[] hits1 = Physics.RaycastAll(ray, range);
            if (hits1.Length > 0)
            {
                RaycastHit closestHit = hits1[0];

                foreach (RaycastHit h in hits1)
                {
                    if (h.distance < closestHit.distance)
                    {
                        closestHit = h;
                    }
                }

                m_TargetPoint = closestHit.point;
            }
            m_TargetPointTransform.position = m_TargetPoint;


            m_FireTime -= Time.deltaTime;
            if (m_FireTime < 0)
                m_FireTime = 0;

            if (InputControl.m_Main.m_Fire)
            {
                if (m_FireTime == 0)
                {
                    for (int i = 0; i < 2; i++)
                    {
                        GameObject obj = Instantiate(m_BulletPrefab);
                        obj.transform.position = m_GunPoints[i].position;
                        obj.transform.forward = m_TargetPoint - m_GunPoints[i].position;

                        obj = Instantiate(m_BulletFirePrefab);
                        obj.transform.position = m_GunPoints[i].position;
                        obj.transform.SetParent(m_GunPoints[i]);
                        Destroy(obj, 2);
                    }


                    m_FireTime = .1f;
                }
            }

            CheckCrash();
        }

        public void CheckCrash()
        {
            bool crashed = false;
            Collider[] hits = Physics.OverlapSphere(transform.position, 1.5f);
            foreach (Collider hit in hits)
            {
                if (hit.gameObject != gameObject)
                {
                    crashed = true;
                    break;
                }
            }

            if (transform.position.y <= 2)
            {
                crashed = true;
            }

            if (crashed)
            {
                GameObject obj = Instantiate(m_ExplodeParticle);
                obj.transform.position = transform.position;
                obj.transform.localScale = 2 * Vector3.one;

                GameControl.m_Current.HandleGameOver();

                gameObject.SetActive(false);
            }
        }

        void LateUpdate()
        {

            m_CamTransform.rotation = transform.rotation * Quaternion.Euler(-1f * m_Angle.y, 0, 0);
            m_CamTransform.position = transform.position + m_CamTransform.rotation * new Vector3(-.04f * m_Angle.x, 3 + .05f * m_TurnSpeed.y, -16); //+ m_Base.rotation * new Vector3(0, 2, -8);

            m_CamTransform.position += 0.1f * new Vector3(Mathf.Sin(2 * Time.time), Mathf.Cos(4 * Time.time), Mathf.Sin(1f * Time.time));
        }
    }
}

