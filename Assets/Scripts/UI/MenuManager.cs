using UnityEngine;

public class MenuManager : MonoBehaviour
{
    [SerializeField]
    Canvas mainMenuCanvas;
    [SerializeField]
    Canvas playCanvas;

    [SerializeField]
    Canvas KOTHcanvas;
    [SerializeField]
    KOTHlobby KOTHlobby;

    [SerializeField]
    ConfigureLobbyNet configureLobbyNet;

    public void PlayButton()
    {
        mainMenuCanvas.gameObject.SetActive(false);
        playCanvas.gameObject.SetActive(true);
    }

    public void KOTHbutton()
    {
        playCanvas.gameObject.SetActive(false);
        KOTHcanvas.gameObject.SetActive(true);
        configureLobbyNet.gamelobby = KOTHlobby;
    }


    public void MenuReturn()
    {
        playCanvas.gameObject.SetActive(false);
        mainMenuCanvas.gameObject.SetActive(true);
    }
    public void Quit()
    {
        Application.Quit();
    }

}
