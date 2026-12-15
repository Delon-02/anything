
using UnityEngine;
using UnityEngine.SceneManagement;

public class SellingSceneController : MonoBehaviour
{
    public void ReturnToBakery()
    {
        SceneManager.LoadScene("Bakery");
    }
}
