using System.Collections;
using System.Collections.Generic;
using UnityEngine;
namespace AirBattle
{
    public class InputControl : MonoBehaviour
    {

        //--inputs
        [HideInInspector]
        public Vector3 m_Movement;
        [HideInInspector]
        public bool m_Fire;


        public bool m_mobileControl = false;

        public static InputControl m_Main;

        void Awake()
        {
            m_Main = this;
        }
        // Start is called before the first frame update
        void Start()
        {
            if (!m_mobileControl)
            {
                Cursor.lockState = CursorLockMode.Locked;
            }
        }

        // Update is called once per frame
        void Update()
        {
            m_Movement = Vector3.zero;
            m_Fire = false;

            if (m_mobileControl)
            {
                if (Joystick.m_Main != null)
                {
                    m_Movement.x = Joystick.m_Main.LeftStick.StickDirection.x;
                    m_Movement.y = Joystick.m_Main.LeftStick.StickDirection.y;


                    if (Joystick.m_Main.ButtonA.Hold)
                        m_Fire = true;

                }
            }
            else
            {
                m_Movement.x = Input.GetAxis("Horizontal");
                m_Movement.y = Input.GetAxis("Vertical");

                if (Input.GetKey(KeyCode.Z))
                    m_Fire = true;

            }

            m_Movement = Vector3.ClampMagnitude(m_Movement, 1.0f);
        }
    }
}