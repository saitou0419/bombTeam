using UnityEngine;

public class explanationImageController : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }
    public GameObject displayImage;
    public GameObject closeImage;

    public void ShowImage()
    {
        displayImage.SetActive(true);
    }
    public void CloseImage()
    {
        closeImage.SetActive(false);
    }
}
