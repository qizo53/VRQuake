using UnityEngine;
using UnityEngine.SceneManagement;

public class SceneManagerController : MonoBehaviour
{
    // 按鈕一呼叫：去家裡
    public void GoToHome()
    {
        SceneManager.LoadScene("1_Home");
    }

    // 按鈕二呼叫：去學校
    public void GoToSchool()
    {
        SceneManager.LoadScene("2_School");
    }

    // 按鈕三呼叫：去購物中心
    public void GoToMall()
    {
        SceneManager.LoadScene("3_Mall");
    }
}