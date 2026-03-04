using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlayerController : MonoBehaviour
{
    public CharacterController cc;
    public float speed;
    public float jumpHeight = 1.5f;
    public float gravity = -9.83f;
    private int test = 4;

    private float verticalVel; // y 方向速度（m/s）
    // Start is called before the first frame update
    void Start()
    {
        Debug.Log("人物2更改");
    }

    // Update is called once per frame
    void Update()
    {
        float h = Input.GetAxisRaw("Horizontal");
        float v = Input.GetAxisRaw("Vertical");
        Vector3 move = (transform.right * h + transform.forward * v).normalized;
        Vector3 horizontal = move * Time.deltaTime;

        Vector3 horizontalDisplacement = move * speed * Time.deltaTime;

        // 3) 地面检测 + 跳跃
        if (cc.isGrounded)
        {
            if (verticalVel < 0) verticalVel = -2f; // 贴地，避免“悬空抖动”
            if (Input.GetKeyDown(KeyCode.Space))
            {
                // v = sqrt(2gh)  注意 gravity 是负值
                verticalVel = Mathf.Sqrt(jumpHeight * -2f * gravity);//给一个初速度
            }
        }

        // 4) 重力积分：速度 += g * dt
        verticalVel += gravity * Time.deltaTime;

        // 5) 竖直位移
        Vector3 verticalDisplacement = Vector3.up * verticalVel * Time.deltaTime;

        // 6) 最终移动：一次 Move（也可拆成两次）
        cc.Move(horizontalDisplacement + verticalDisplacement);
        
    }
}
