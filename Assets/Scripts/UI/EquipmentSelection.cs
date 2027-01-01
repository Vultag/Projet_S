using Unity.Netcode;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class EquipmentSelection : MonoBehaviour
{
    [HideInInspector]
    public GameObject heldEquipment;

    public Canvas canvas;

    [HideInInspector]
    public PowerUp[] menuEquipedPowerUpMap = new PowerUp[8];

    public MenuPowerupSlot[] menuPowerupSlots;

    [SerializeField]
    private ConfigureLobbyNet configureLobbyNet;
    [SerializeField]
    private GameObject[] menuPowerupDisplaySlots;

    public void OpenLoadoutEdit()
    {
        for (int i = 0; i < menuPowerupDisplaySlots.Length; i++)
        {
            if (menuPowerupDisplaySlots[i].transform.childCount > 0) Destroy(menuPowerupDisplaySlots[i].transform.GetChild(0).gameObject);
        }
        gameObject.SetActive(true);
    }


    public void changeEquipment(int atIdx, PowerUp newEquipment)
    {
        menuEquipedPowerUpMap[atIdx] = newEquipment;
    }

    public void ConfirmLoadout()
    {

        configureLobbyNet.ConfirmPlayerLoadoutRpc(NetworkManager.Singleton.LocalClientId, menuEquipedPowerUpMap);


        for (int i = 0; i < menuPowerupSlots.Length; i++) 
        {
            if (menuPowerupSlots[i].powerupInSlot == null) continue;
            switch (menuPowerupSlots[i].powerupInSlot.powerUp)
            {
                case PowerUp.None:
                    break;
                case PowerUp.GraplinHook:
                    GameObject MenuGraplinHookPrefab = Resources.Load<GameObject>("Prefabs/Menu/GraplingHookMenuUI");
                    GameObject MenuGraplinHookPrefabInstance = Instantiate(MenuGraplinHookPrefab, menuPowerupDisplaySlots[i].transform);
                    MenuGraplinHookPrefab = null;
                    break;
                case PowerUp.Propeller:
                    GameObject PropellerMenuUIPrefab = Resources.Load<GameObject>("Prefabs/Menu/PropellerMenuUI");
                    GameObject PropellerMenuUIInstance = Instantiate(PropellerMenuUIPrefab, menuPowerupDisplaySlots[i].transform);
                    PropellerMenuUIPrefab = null;
                    break;
                case PowerUp.AntiGravityModule:
                    GameObject AntiGravityModuleMenuUIPrefab = Resources.Load<GameObject>("Prefabs/Menu/AntiGravityModuleMenuUI");
                    GameObject AntiGravityModuleMenuUIInstance = Instantiate(AntiGravityModuleMenuUIPrefab, menuPowerupDisplaySlots[i].transform);
                    AntiGravityModuleMenuUIPrefab = null;
                    break;
                case PowerUp.StickyFoam:
                    GameObject StickyFoamMenuUIPrefab = Resources.Load<GameObject>("Prefabs/Menu/StickyFoamMenuUI");
                    GameObject StickyFoamMenuUIInstance = Instantiate(StickyFoamMenuUIPrefab, menuPowerupDisplaySlots[i].transform);
                    StickyFoamMenuUIPrefab = null;
                    break;
                case PowerUp.Flail:
                    GameObject FlailMenuUIPrefab = Resources.Load<GameObject>("Prefabs/Menu/FlailMenuUI");
                    GameObject FlailMenuUIInstance = Instantiate(FlailMenuUIPrefab, menuPowerupDisplaySlots[i].transform);
                    FlailMenuUIPrefab = null;
                    break;
                default:
                    break;
            }
            

        }

        gameObject.SetActive(false);
    }




    /// <summary>
    /// OPTI 
    /// be able to drop powerupMenu on slots with raycast
    /// </summary>
    /// <param name="raycastOrNot"></param>
    public void raycastOnSlots(bool raycastOrNot)
    {
        foreach (var slot in menuPowerupSlots) 
        {
            if(slot.powerupInSlot!=null)
            {
                slot.powerupInSlot.GetComponent<Image>().raycastTarget = !raycastOrNot;
            }
        }
    }


}
