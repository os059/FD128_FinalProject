using UnityEngine;
using UnityEngine.SceneManagement;

public class ScrollSwitcher : MonoBehaviour
{
    public void IngredientStatusList()
    {
        SceneManager.LoadScene("IngredientStatusList"); 
    }

    public void BackToArea()
    {
        SceneManager.LoadScene("Interior");
    }
}