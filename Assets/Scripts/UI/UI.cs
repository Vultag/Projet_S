using System;
using System.Globalization;
using TMPro;
using Unity.Mathematics;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;


public enum PowerUp
{
    None,
    GraplinHook,
    Propeller,
    AntiGravityModule,
    AutoTurret,
    Rifle,
    GrenadeLauncher,
    StickyFoam,
    Flail,
}

public class UI : MonoBehaviour
{
    [HideInInspector]
    public UIRaycast uiRaycast;

    [HideInInspector]
    public Player player;
    [HideInInspector]
    public PlayerNet playerNet;

    [SerializeField]
    private Image rightDirImage;
    [SerializeField]
    private Image leftDirImage;
    private Color buttonPressedColor = new Color(1, 1, 1, 0.8f);
    private Color buttonIdleColor = new Color(1, 1, 1, 0.2f);
    [SerializeField]
    private Image leftJScooldownImage;
    [SerializeField]
    private Image rightJScooldownImage;
    [SerializeField]
    private Image leftJSImage;
    [SerializeField]
    private Image rightJSImage;

    public GameObject respawnPoint;

    [SerializeField]
    private RectTransform leftjoystickRect;
    [SerializeField]
    private RectTransform rightjoystickRect;

    [SerializeField]
    private Slider energyBar;
    [SerializeField]
    private Slider healthBar;

    private InputAction finger1Pos;
    private InputAction finger1Press;
    private InputAction finger2Pos;
    private InputAction finger2Press;
    private byte activeFinger;
    private bool aimAction;

    public InputActionAsset PlayerInputs;

    private float rightPressed;
    private float leftPressed;

    private float jumpCooldown = 1;
    private byte activeJumpCooldown = 0;

    public GameObject hookDisableButton;

    [SerializeField]
    private GameObject[] powerUpsUISlot;
    //private Button[] powerUpsUIbuttons = new Button[8];
    //private TextMeshProUGUI[] weaponsAmmoText = new TextMeshProUGUI[8];
    private UiEquipment[] uiEquipments = new UiEquipment[8];


    [SerializeField]
    public GameObject aliveUI;
    [SerializeField]
    public GameObject deadUI;



    uint localUIstatesBitmask;
    /*
     *  UI STATES 32 BITMASK
     *  
     *  bitmask continuously updatedwith server information, local ui copy check difference and update respectively once per frame
     * 
     * 1 = powerup 1 state
     * 2 = powerup 2 state
     * 3 = powerup 3 state
     * 4 = powerup 4 state
     * 5 = powerup 5 state
     * 6 = powerup 6 state
     * 7 = powerup 7 state
     * 8 = powerup 8 state
     * 9 = powerup 1 substate
     * 10 = powerup 2 substate
     * 11 = powerup 3 substate
     * 12 = powerup 4 substate
     * 13 = powerup 5 substate
     * 14 = powerup 6 substate
     * 15 = powerup 7 substate
     * 16 = powerup 8 substate
     * 17 = weapon 1 ammo
     * 18 = weapon 2 ammo
     * 19 = weapon 3 ammo
     * 20 = weapon 4 ammo
     * 21 = weapon 5 ammo
     * 22 = weapon 6 ammo
     * 23 = weapon 7 ammo
     * 24 = weapon 8 ammo
     *
     * 25 = alive or dead UI
     * 
     * 
     * 
     */



    private void Awake()
    {
        player.ui = this.GetComponent<UI>();

        finger1Pos = InputSystem.actions.FindAction("Finger1Pos");
        finger1Press = InputSystem.actions.FindAction("Finger1Press");
        finger2Pos = InputSystem.actions.FindAction("Finger2Pos");
        finger2Press = InputSystem.actions.FindAction("Finger2Press");

    }

    private void OnEnable()
    {
        PlayerInputs.FindActionMap("Player").Enable();
        finger1Press.started += Finger1Started;
        finger1Press.canceled += Finger1Canceled;

        finger2Press.started += Finger2Started;
        finger2Press.canceled += Finger2Canceled;
    }

    private void OnDisable()
    {
        finger1Press.started -= Finger1Started;
        finger1Press.canceled -= Finger1Canceled;

        finger2Press.started -= Finger2Started;
        finger2Press.canceled -= Finger2Canceled;

        //if (shot)
        //{
        //    graplingNet.grapleActive.Value = false;
        //    player.ConsumePowerup(PowerUps.GraplinHook, 1);
        //    shot = false;
        //}
        //shootAtempt = false;
        PlayerInputs.FindActionMap("Player").Disable();
    }
    



    private void Start()
    {
        Application.targetFrameRate = 60;
        uiRaycast = new UIRaycast(this.GetComponent<Canvas>());

        GameObject CancelPowerUpUIPrefab = Resources.Load<GameObject>("Prefabs/PowerUpsUI/CancelPowerUpUI");
        for (int i = 0; i < 8; i++)
        {
            switch (playerNet.equipedPowerUpMap[i])
            {
                case PowerUp.None:
                    break;
                case PowerUp.GraplinHook:

                    GameObject GraplinHookUIPrefab = Resources.Load<GameObject>("Prefabs/PowerUpsUI/GraplingHookUIButton");
                    GameObject GraplinHookUIInstance = Instantiate(GraplinHookUIPrefab, powerUpsUISlot[i].transform);
                    int GraplinHookIdx = i;
                    uiEquipments[i] = GraplinHookUIInstance.GetComponent<UiEquipment>();
                    GraplinHookUIInstance.GetComponent<Button>().onClick.AddListener(() => SelectPowerUp(GraplinHookIdx));
                    var GraplinHookUiLink = playerNet.powerUpsGB[i].gameObject.AddComponent<PowerUpUiLink>();
                    GraplinHookUiLink.UIobject = GraplinHookUIInstance.transform.GetChild(0).gameObject;

                    GraplinHookUIPrefab = null;

                    GameObject GraplinHookUICancelInstance = Instantiate(CancelPowerUpUIPrefab, GraplinHookUIInstance.transform);
                    GraplinHookUICancelInstance.GetComponent<Button>().onClick.AddListener(() => player.RegisterAction(Action.PowerUpPassifAction1, new Vector2(GraplinHookIdx,0)));
                    var GraplinHookCancelUiLink = playerNet.powerUpsGB[i].GetComponent<Grapling>().hook.gameObject.AddComponent<PowerUpUiLink>();
                    GraplinHookCancelUiLink.UIobject = GraplinHookUICancelInstance;

                    break;
                case PowerUp.Propeller:

                    GameObject PropellerUIPrefab = Resources.Load<GameObject>("Prefabs/PowerUpsUI/PropellerUIButton");
                    GameObject PropellerUIInstance = Instantiate(PropellerUIPrefab, powerUpsUISlot[i].transform);
                    int PropellerIdx = i;
                    uiEquipments[i] = PropellerUIInstance.GetComponent<UiEquipment>();
                    PropellerUIInstance.GetComponent<Button>().onClick.AddListener(() => SelectPowerUp(PropellerIdx));
                    var PropellerSelectUiLink = playerNet.powerUpsGB[i].gameObject.AddComponent<PowerUpUiLink>();
                    PropellerSelectUiLink.UIobject = PropellerUIInstance.transform.GetChild(0).gameObject;

                    PropellerUIPrefab = null;

                    break;
                case PowerUp.StickyFoam:

                    GameObject StickyFoamUIPrefab = Resources.Load<GameObject>("Prefabs/PowerUpsUI/StickyFoamUIButton");
                    GameObject StickyFoamUIInstance = Instantiate(StickyFoamUIPrefab, powerUpsUISlot[i].transform);
                    int StickyFoamIdx = i;
                    uiEquipments[i] = StickyFoamUIInstance.GetComponent<UiEquipment>();
                    StickyFoamUIInstance.GetComponent<Button>().onClick.AddListener(() => ChangePassivePowerUp(StickyFoamIdx));

                    var StickyFoamActiveUiLink = playerNet.powerUpsGB[i].gameObject.AddComponent<PowerUpUiLink>();
                    StickyFoamActiveUiLink.UIobject = StickyFoamUIInstance.transform.GetChild(0).gameObject;

                    StickyFoamUIPrefab = null;

                    break;
                case PowerUp.AntiGravityModule:

                    GameObject antiGravityModuleUIPrefab = Resources.Load<GameObject>("Prefabs/PowerUpsUI/AntiGravityModuleUIButton");
                    GameObject antiGravityModuleUIInstance = Instantiate(antiGravityModuleUIPrefab, powerUpsUISlot[i].transform);
                    int antiGravityModuleIdx = i;
                    uiEquipments[i] = antiGravityModuleUIInstance.GetComponent<UiEquipment>();
                    antiGravityModuleUIInstance.GetComponent<Button>().onClick.AddListener(() => ChangePassivePowerUp(antiGravityModuleIdx));

                    var antiGravityModuleActiveUiLink = playerNet.powerUpsGB[i].gameObject.AddComponent<PowerUpUiLink>();
                    antiGravityModuleActiveUiLink.UIobject = antiGravityModuleUIInstance.transform.GetChild(0).gameObject;

                    StickyFoamUIPrefab = null;

                    break;
                case PowerUp.AutoTurret:

                    GameObject AutoTurretUIPrefab = Resources.Load<GameObject>("Prefabs/PowerUpsUI/AutoTurretUIButton");
                    GameObject AutoTurretUIInstance = Instantiate(AutoTurretUIPrefab, powerUpsUISlot[i].transform);
                    AutoTurretUIInstance.GetComponent<Image>().color = Color.blue;
                    int AutoTurretIdx = i;
                    uiEquipments[i] = AutoTurretUIInstance.GetComponent<UiEquipment>();
                    AutoTurretUIInstance.GetComponent<Button>().onClick.AddListener(() => ChangePassivePowerUp(AutoTurretIdx));

                    var AutoTurretActiveUiLink = playerNet.powerUpsGB[i].gameObject.AddComponent<PowerUpUiLink>();
                    AutoTurretActiveUiLink.UIobject = AutoTurretUIInstance.transform.GetChild(0).gameObject;

                    AutoTurretUIPrefab = null;

                    break;
                case PowerUp.Rifle:

                    GameObject RifleUIPrefab = Resources.Load<GameObject>("Prefabs/PowerUpsUI/RifleUIButton");
                    GameObject RifleUIInstance = Instantiate(RifleUIPrefab, powerUpsUISlot[i].transform);
                    RifleUIInstance.GetComponent<Image>().color = Color.lightGray;
                    int RifleIdx = i;
                    uiEquipments[i] = RifleUIInstance.GetComponent<UiEquipment>();
                    RifleUIInstance.GetComponent<Button>().onClick.AddListener(() => SelectPowerUp(RifleIdx));

                    RifleUIPrefab = null;

                    break;
                case PowerUp.GrenadeLauncher:

                    GameObject GNLUIPrefab = Resources.Load<GameObject>("Prefabs/PowerUpsUI/GrenadeLauncherUIButton");
                    GameObject GNLUIInstance = Instantiate(GNLUIPrefab, powerUpsUISlot[i].transform);
                    GNLUIInstance.GetComponent<Image>().color = Color.lightGray;
                    int GNLIdx = i;
                    uiEquipments[i] = GNLUIInstance.GetComponent<UiEquipment>();
                    GNLUIInstance.GetComponent<Button>().onClick.AddListener(() => SelectPowerUp(GNLIdx));

                    GNLUIPrefab = null;

                    break;
                case PowerUp.Flail:

                    GameObject FlailUIPrefab = Resources.Load<GameObject>("Prefabs/PowerUpsUI/FlailUIButton");
                    GameObject FlailUIInstance = Instantiate(FlailUIPrefab, powerUpsUISlot[i].transform);
                    FlailUIInstance.GetComponent<Image>().color = Color.blue;
                    int FlailIdx = i;
                    uiEquipments[i] = FlailUIInstance.GetComponent<UiEquipment>();
                    FlailUIInstance.GetComponent<Button>().onClick.AddListener(() => ChangePassivePowerUp(FlailIdx));

                    var FlailUiLink = playerNet.powerUpsGB[i].gameObject.AddComponent<PowerUpUiLink>();
                    FlailUiLink.UIobject = FlailUIInstance.transform.GetChild(0).gameObject;

                    StickyFoamUIPrefab = null;

                    break;
            }
        }
        CancelPowerUpUIPrefab = null;
        Resources.UnloadUnusedAssets();


    }


    private void FixedUpdate()
    {
        if (aimAction)
        {
            Vector2 aimTarget = Camera.main.ScreenToWorldPoint(activeFinger == 1 ? finger1Pos.ReadValue<Vector2>() : finger2Pos.ReadValue<Vector2>()) - player.PlayerBody.transform.position;
            player.RegisterAction(Action.Aim, aimTarget);
        }
    }
    private void Update()
    {
        SyncUIstates();

        /// OPTI
        uiRaycast.RebuildCache();
        /// OPTI
        energyBar.value = playerNet.mechanicalState.energy / 100f;
        healthBar.value = playerNet.health / 100f;

        jumpCooldown = jumpCooldown - (Time.deltaTime * activeJumpCooldown);
        leftJScooldownImage.fillAmount = 1 - jumpCooldown / 1f;
        rightJScooldownImage.fillAmount = 1 - jumpCooldown / 1f;
        if (jumpCooldown <= 0)
        {
            jumpCooldown = 1;
            activeJumpCooldown = 0;
            leftJSImage.color = new Color(1, 1, 1, 1);
            rightJSImage.color = new Color(1, 1, 1, 1);
        }


    }


    private void Finger1Started(InputAction.CallbackContext ctx)
    {
        ProcessPressStarted(1);
    }

    private void Finger1Canceled(InputAction.CallbackContext ctx)
    {
        ProcessPressReleased(1);
    }

    private void Finger2Started(InputAction.CallbackContext ctx)
    {
        ProcessPressStarted(2);
    }

    private void Finger2Canceled(InputAction.CallbackContext ctx)
    {
        ProcessPressReleased(2);
    }

    public void ProcessPressStarted(byte fingerIdx)
    {
        if (activeFinger != 0)
            return;

        var pos = fingerIdx == 1 ? finger1Pos.ReadValue<Vector2>() : finger2Pos.ReadValue<Vector2>();

        if (!uiRaycast.PointerOverUI(pos))
        {
            aimAction = true;
            activeFinger = fingerIdx;
            player.RegisterAction(Action.PressStarted, Camera.main.ScreenToWorldPoint(pos) - player.PlayerBody.transform.position);
        }

        ////if (!uiRaycast.PointerOverUI(pos))
        ////{
        ////    activeFinger = fingerIdx;

        ////    switch (playerNet.mechanicalState.selectedPowerUpIdx >= 0? playerNet.equipedPowerUpMap[playerNet.mechanicalState.selectedPowerUpIdx] : 0)
        ////    {
        ////        case PowerUp.None:

        ////            break;
        ////        case PowerUp.GraplinHook:
        ////            aimAction = true;
        ////            player.RegisterAction(Action.PowerUpAction2, new Vector2(playerNet.mechanicalState.selectedPowerUpIdx,0));
        ////            break;
        ////        case PowerUp.Propeller:
        ////            aimAction = true;
        ////            //player.RegisterAction(Action.PowerUpAction1, Vector2.zero);
        ////            break;
        ////        case PowerUp.Rifle:
        ////            aimAction = true;
        ////            player.RegisterAction(Action.PowerUpAction1, Camera.main.ScreenToWorldPoint(pos) - player.PlayerBody.transform.position);
        ////            break;
        ////        case PowerUp.GrenadeLauncher:
        ////            aimAction = true;
        ////            player.RegisterAction(Action.PowerUpAction1, Camera.main.ScreenToWorldPoint(pos) - player.PlayerBody.transform.position);
        ////            break;
        ////    }
        ////}
    }
    public void ProcessPressReleased(byte fingerIdx)
    {

        if (activeFinger != fingerIdx)
            return;

        var pos = fingerIdx == 1 ? finger1Pos.ReadValue<Vector2>() : finger2Pos.ReadValue<Vector2>();

        {
            player.RegisterAction(Action.PressReleased, Camera.main.ScreenToWorldPoint(pos) - player.PlayerBody.transform.position);
            aimAction = false;
            activeFinger = 0;
        }

        //if (!uiRaycast.PointerOverUI(pos))
        ////{

        ////    switch (playerNet.mechanicalState.selectedPowerUpIdx >= 0 ? playerNet.equipedPowerUpMap[playerNet.mechanicalState.selectedPowerUpIdx] : 0)
        ////    {
        ////        case PowerUp.None:

        ////            break;
        ////        case PowerUp.GraplinHook:
        ////            player.RegisterAction(Action.PowerUpAction1, Camera.main.ScreenToWorldPoint(pos) - player.PlayerBody.transform.position);
        ////            break;
        ////        case PowerUp.Propeller:
        ////            player.RegisterAction(Action.PowerUpAction2, Vector2.zero);
        ////            break;
        ////        case PowerUp.Rifle:
        ////            player.RegisterAction(Action.PowerUpAction2, Vector2.zero);
        ////            break;
        ////        case PowerUp.GrenadeLauncher:
        ////            player.RegisterAction(Action.PowerUpAction2, Vector2.zero);
        ////            break;
        ////    }
        ////}
        ////aimAction = false;
        ////activeFinger = 0;
    }

    public void SelectPowerUp(int powerUpIdx)
    {
        ////if (playerNet.mechanicalState.selectedPowerUpIdx == powerUpIdx) powerUpIdx = -1;
        player.RegisterAction(Action.ChangeSelectedPowerUp, new Vector2(powerUpIdx, 0));
    }
    public void ChangePassivePowerUp(int powerUpIdx)
    {
        player.RegisterAction(Action.ChangePassivePowerUp, new Vector2(powerUpIdx, 0));
    }
    //public void CancelPowerUp(int powerUpIdx)
    //{
    //    player.RegisterAction(Action.CancelPowerUp, new Vector2(powerUpIdx, 0));
    //}

    public void LeftDirPressed()
    {
        leftPressed = -1;
        if (rightPressed + leftPressed == 0)
        {
            leftDirImage.color = buttonIdleColor;
            rightDirImage.color = buttonIdleColor;
        }
        else
        {
            leftDirImage.color = buttonPressedColor;
        }
        player.rollDirection = rightPressed + leftPressed;
    }
    public void LeftDirReleased()
    {
        leftPressed = 0;
        leftDirImage.color = buttonIdleColor;
        if (rightPressed == 1)
        {
            rightDirImage.color = buttonPressedColor;
        }
        player.rollDirection = rightPressed + leftPressed;
    }
    public void RightDirPressed()
    {
        rightPressed = 1;
        if (rightPressed + leftPressed == 0)
        {
            leftDirImage.color = buttonIdleColor;
            rightDirImage.color = buttonIdleColor;
        }
        else
        {
            rightDirImage.color = buttonPressedColor;
        }
        player.rollDirection = rightPressed + leftPressed;
    }
    public void RightDirReleased()
    {
        rightPressed = 0;
        rightDirImage.color = buttonIdleColor;
        if (leftPressed == 1)
        {
            leftDirImage.color = buttonPressedColor;
        }
        player.rollDirection = rightPressed + leftPressed;
    }
    public void JoystickReleased(Vector2 dir)
    {
        if (activeJumpCooldown == 0)
        {
            player.ArmJumping(dir);
            activeJumpCooldown = 1;
            rightJSImage.color = buttonIdleColor;
            leftJSImage.color = buttonIdleColor;
        }
    }

    public void RespawnSwitch(bool deadOrAlive)
    {
        aliveUI.SetActive(deadOrAlive);
        deadUI.SetActive(!deadOrAlive);
        if (deadOrAlive)
        {
        finger1Press.started += Finger1Started;
        finger1Press.canceled += Finger1Canceled;

        finger2Press.started += Finger2Started;
        finger2Press.canceled += Finger2Canceled;
        }
        else
        {
            finger1Press.started -= Finger1Started;
            finger1Press.canceled -= Finger1Canceled;

            finger2Press.started -= Finger2Started;
            finger2Press.canceled -= Finger2Canceled;
        }
    }

    private void SyncUIstates()
    {
        var UIstatesBitmaskUpdate = localUIstatesBitmask ^ playerNet.syncedUIstatesBitmask;
        while (UIstatesBitmaskUpdate > 0)
        {
            int bitPlacement = (31 - math.lzcnt(UIstatesBitmaskUpdate));
            uint evaluatedBit = 1u << bitPlacement;
            /// opti
            switch (evaluatedBit)
            {
                case 1u << 0:
                    if (((UIstatesBitmaskUpdate >> bitPlacement) & 1) == 1)
                    {
                        uiEquipments[0].powerUpsUIbutton.Select();
                    }
                    else
                    {
                        EventSystem.current.SetSelectedGameObject(null);
                    }

                    break;
                case 1u << 1:
                    if (((UIstatesBitmaskUpdate >> bitPlacement) & 1) == 1)
                    {
                        uiEquipments[1].powerUpsUIbutton.Select();
                    }
                    else
                    {
                        EventSystem.current.SetSelectedGameObject(null);
                    }

                    break;
                case 1u << 2:
                    if (((UIstatesBitmaskUpdate >> bitPlacement) & 1) == 1)
                    {
                        uiEquipments[2].powerUpsUIbutton.Select();
                    }
                    else
                    {
                        EventSystem.current.SetSelectedGameObject(null);
                    }

                    break;
                case 1u << 3:
                    if (((UIstatesBitmaskUpdate >> bitPlacement) & 1) == 1)
                    {
                        uiEquipments[3].powerUpsUIbutton.Select();
                    }
                    else
                    {
                        EventSystem.current.SetSelectedGameObject(null);
                    }

                    break;
                case 1u << 4:
                    if (((UIstatesBitmaskUpdate >> bitPlacement) & 1) == 1)
                    {
                        uiEquipments[4].powerUpsUIbutton.Select();
                    }
                    else
                    {
                        EventSystem.current.SetSelectedGameObject(null);
                    }

                    break;
                case 1u << 5:
                    if (((UIstatesBitmaskUpdate >> bitPlacement) & 1) == 1)
                    {
                        uiEquipments[5].powerUpsUIbutton.Select();
                    }
                    else
                    {
                        EventSystem.current.SetSelectedGameObject(null);
                    }

                    break;
                case 1u << 6:
                    if (((UIstatesBitmaskUpdate >> bitPlacement) & 1) == 1)
                    {
                        uiEquipments[6].powerUpsUIbutton.Select();
                    }
                    else
                    {
                        EventSystem.current.SetSelectedGameObject(null);
                    }

                    break;
                case 1u << 7:
                    if (((UIstatesBitmaskUpdate >> bitPlacement) & 1) == 1)
                    {
                        uiEquipments[7].powerUpsUIbutton.Select();
                    }
                    else
                    {
                        EventSystem.current.SetSelectedGameObject(null);
                    }

                    break;


                case 1u << 16:

                    uiEquipments[0].weaponAmmoText.text = playerNet.weaponsAmmo[0].ToString();
                    playerNet.syncedUIstatesBitmask &= ~evaluatedBit;
                    break;
                case 1u << 17:

                    uiEquipments[1].weaponAmmoText.text = playerNet.weaponsAmmo[1].ToString();
                    playerNet.syncedUIstatesBitmask &= ~evaluatedBit;
                    break;
                case 1u << 18:

                    uiEquipments[2].weaponAmmoText.text = playerNet.weaponsAmmo[2].ToString();
                    playerNet.syncedUIstatesBitmask &= ~evaluatedBit;
                    break;
                case 1u << 19:

                    uiEquipments[3].weaponAmmoText.text = playerNet.weaponsAmmo[3].ToString();
                    playerNet.syncedUIstatesBitmask &= ~evaluatedBit;
                    break;
                case 1u << 20:

                    uiEquipments[4].weaponAmmoText.text = playerNet.weaponsAmmo[4].ToString();
                    playerNet.syncedUIstatesBitmask &= ~evaluatedBit;
                    break;
                case 1u << 21:

                    uiEquipments[5].weaponAmmoText.text = playerNet.weaponsAmmo[5].ToString();
                    playerNet.syncedUIstatesBitmask &= ~evaluatedBit;
                    break;
                case 1u << 22:

                    uiEquipments[6].weaponAmmoText.text = playerNet.weaponsAmmo[6].ToString();
                    playerNet.syncedUIstatesBitmask &= ~evaluatedBit;
                    break;
                case 1u << 23:

                    uiEquipments[7].weaponAmmoText.text = playerNet.weaponsAmmo[7].ToString();
                    playerNet.syncedUIstatesBitmask &= ~evaluatedBit;
                    break;








                case 1u << 24:
                    Debug.Log("die ui");
                    break;

            }
            UIstatesBitmaskUpdate &= ~evaluatedBit;
        }
        localUIstatesBitmask = playerNet.syncedUIstatesBitmask;
    }

}
