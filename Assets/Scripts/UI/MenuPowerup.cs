using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class MenuPowerup : MonoBehaviour, IDragHandler, IEndDragHandler, IPointerUpHandler, IPointerDownHandler,IBeginDragHandler
{

    EquipmentSelection equipmentSelection;

    [HideInInspector]
    public Vector3 startPos;

    [HideInInspector]
    public MenuPowerupSlot equipedSlot;
    [HideInInspector]
    public bool justEquiped;

    public PowerUp powerUp;

    private void Start()
    {
        equipmentSelection = this.transform.parent.GetComponent<EquipmentSelection>();
        startPos = this.transform.position;
    }


    public void OnPointerUp(PointerEventData eventData)
    {
        if(eventData.dragging == false)
        {
            transform.position = equipedSlot != null ? new Vector3(equipedSlot.transform.position.x, equipedSlot.transform.position.y, equipedSlot.transform.position.z): startPos;
            GetComponent<Image>().raycastTarget = true;
            equipmentSelection.raycastOnSlots(false);
            equipmentSelection.heldEquipment = null;
        }


    }
    public void OnPointerDown(PointerEventData eventData)
    {
        equipmentSelection.heldEquipment = this.gameObject;

        var pos = Camera.main.ScreenToWorldPoint(eventData.position);

        transform.position = new Vector3(pos.x, pos.y, transform.position.z);

        GetComponent<Image>().raycastTarget = false;
        equipmentSelection.raycastOnSlots(true);
    }
    public void OnDrag(PointerEventData eventData)
    {
        var pos = Camera.main.ScreenToWorldPoint(eventData.position);

        transform.position = new Vector3(pos.x, pos.y, transform.position.z);
    }

    public void OnEndDrag(PointerEventData eventData)
    {


        equipmentSelection.raycastOnSlots(false);
        GetComponent<Image>().raycastTarget = true;
        if (justEquiped == false)
        {
            transform.position = startPos;
            if (equipedSlot != null)
            {
                equipedSlot.powerupInSlot = null;
                equipmentSelection.changeEquipment(equipedSlot.slotIdx, PowerUp.None);
            }
            equipedSlot = null;
        }
        else
        {
            transform.position = new Vector3(equipedSlot.transform.position.x, equipedSlot.transform.position.y, equipedSlot.transform.position.z);
            justEquiped = false;
        }
    }

    public void OnBeginDrag(PointerEventData eventData){}



}
