using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class MenuPowerupSlot : MonoBehaviour, IDropHandler
{
    EquipmentSelection equipmentSelection;

    public int slotIdx;
    [HideInInspector]
    public MenuPowerup powerupInSlot;

    private void Start()
    {
        equipmentSelection = this.transform.parent.GetComponent<EquipmentSelection>();
    }

    public void OnDrop(PointerEventData eventData)
    {
        var newMenuPowerup = equipmentSelection.heldEquipment.GetComponent<MenuPowerup>();

        if (newMenuPowerup.equipedSlot == this)
        {
            newMenuPowerup.justEquiped = true;
            return;
        }

        if (newMenuPowerup.equipedSlot != null)
        {

            /// interchange powerups slot
            if (powerupInSlot != null)
            {
                powerupInSlot.equipedSlot = newMenuPowerup.equipedSlot;
                newMenuPowerup.equipedSlot.powerupInSlot = powerupInSlot;
                powerupInSlot.transform.position = newMenuPowerup.equipedSlot.transform.position;
                powerupInSlot.GetComponent<Image>().raycastTarget = true;
                equipmentSelection.changeEquipment(newMenuPowerup.equipedSlot.slotIdx, equipmentSelection.menuEquipedPowerUpMap[slotIdx]);
            }
            else
            {
                equipmentSelection.changeEquipment(newMenuPowerup.equipedSlot.slotIdx, PowerUp.None);
                newMenuPowerup.equipedSlot.powerupInSlot = null;
            }
        }
        else if (powerupInSlot != null)
        {
            powerupInSlot.equipedSlot = null;
            powerupInSlot.transform.position = powerupInSlot.startPos;
            powerupInSlot.GetComponent<Image>().raycastTarget = true;
        }

        newMenuPowerup.equipedSlot = this;
        newMenuPowerup.justEquiped = true;
        powerupInSlot = newMenuPowerup;
        equipmentSelection.changeEquipment(slotIdx, newMenuPowerup.powerUp);

    }


    public void OnPointerDown(PointerEventData eventData){}
}
