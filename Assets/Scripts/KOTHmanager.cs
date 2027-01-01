using TMPro;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class KOTHmanager : MonoBehaviour, ISyncronizable
{
    /// <summary>
    /// OPTIMIZE :
    /// Use a bit funnel to track ui updates in Update() instead of redondant changes in Tick()
    /// </summary>

    [SerializeField]
    ServerManager serverManager;
    [SerializeField]
    ServerManagerNet serverManagerNet;

    public GameObject winScreen;



    [SerializeField]
    Slider teamA_slider_progress;
    [SerializeField]
    TextMeshProUGUI teamA_progress_txt;
    [SerializeField]
    Slider teamB_slider_progress;
    [SerializeField]
    TextMeshProUGUI teamB_progress_txt;

    [SerializeField]
    RectTransform OvertimeUI;
    [SerializeField]
    Slider overtime_slider;
    [SerializeField]
    TextMeshProUGUI overtime_timer_txt;

    const float progressRate = (0.2f/60f)       * 300;
    const float OVERTIMEtime = 10*60f         * 0.01f;
    const float pointCaptureTime = 3 * 60f       * 0.01f;

    float teamA_progress;
    float overtime_timer;
    float teamB_progress;
    float hill_capture_progress;
    float ROLLBACK_teamA_progress;
    float ROLLBACK_overtime_timer;
    float ROLLBACK_teamB_progress;
    float ROLLBACK_hill_capture_progress;


    [SerializeField]
    Image controlIndicator;
    [SerializeField]
    Image control_Fill_teamLeft;
    [SerializeField]
    Image control_Fill_teamRight;
    [SerializeField]
    Image contestedIcon;

    /// <summary>
    /// 0 -> uncontrolled / capturing
    /// 1 -> left team control
    /// 2 -> right team control
    /// 3 -> OVERTIME left team
    /// 4 -> OVERTIME right team
    /// 5 -> red ownership contested
    /// 6 -> blue ownership contested
    /// </summary>
    ushort KOTHstate;
    short teamLeftContestants;
    short teamRightContestants;
    ushort ROLLBACK_KOTHstate;
    short ROLLBACK_teamLeftContestants;
    short ROLLBACK_teamRightContestants;

    private void Start()
    {
        GameSyncManager.gameManager.map.Syncronized.Add(this);
        overtime_slider.maxValue = OVERTIMEtime;
        overtime_timer = OVERTIMEtime;

        ROLLBACK_hill_capture_progress = hill_capture_progress;
        ROLLBACK_overtime_timer= overtime_timer;
        ROLLBACK_teamA_progress = teamA_progress;
        ROLLBACK_teamB_progress = teamB_progress;
    }

    public void Tick(short relativeTick)
    {
        var HillcaptureBalance = teamRightContestants - teamLeftContestants;
        switch (KOTHstate)
        {
            case 0:
                if(HillcaptureBalance != 0)
                {
                    short dominanteTeam = (short)Mathf.Sign(HillcaptureBalance);
                    hill_capture_progress += Mathf.Sign(HillcaptureBalance);
                    var progress = Mathf.Abs(hill_capture_progress);
                    if (progress >= pointCaptureTime)
                    {
                        ushort teamCaptureId = (ushort)(((dominanteTeam + 1) * 0.5f) + 1);
                        controlIndicator.rectTransform.localPosition = new Vector3(dominanteTeam*Mathf.Abs(controlIndicator.rectTransform.localPosition.x), controlIndicator.rectTransform.localPosition.y, controlIndicator.rectTransform.localPosition.z);
                        KOTHstate = teamCaptureId;
                        hill_capture_progress = teamCaptureId == 1 ? -pointCaptureTime : pointCaptureTime;

                        overtime_timer = OVERTIMEtime;
                        OvertimeUI.gameObject.SetActive(false);
                    }
                }
                else if (teamRightContestants+teamLeftContestants == 0)
                {
                    hill_capture_progress = Mathf.Max( Mathf.Abs(hill_capture_progress) - 0.5f,0) * Mathf.Sign(hill_capture_progress);
                }
                break;

            case 1:
                teamA_progress += HillcaptureBalance <= 0 ? progressRate : 0;
                if (teamA_progress>=100f)
                {
                    teamA_progress = 100f;
                    InitiateOvertimeA();
                    return;
                }
                if (HillcaptureBalance != 0)
                {
                    hill_capture_progress = Mathf.Clamp(hill_capture_progress + Mathf.Sign(HillcaptureBalance),-pointCaptureTime, pointCaptureTime);
                    if (hill_capture_progress >= 0)
                    {
                        KOTHstate = 0;
                        overtime_timer = OVERTIMEtime;
                    }
                }
                else
                {
                    hill_capture_progress = Mathf.Max(hill_capture_progress-1,-pointCaptureTime);
                }
                break;

            case 2:
                teamB_progress += HillcaptureBalance >=0 ? progressRate :0;
                if (teamB_progress >= 100f)
                {
                    teamB_progress = 100f;
                    InitiateOvertimeB();
                    return;
                }
                if (HillcaptureBalance != 0)
                {
                    hill_capture_progress = Mathf.Clamp(hill_capture_progress + Mathf.Sign(HillcaptureBalance), -pointCaptureTime, pointCaptureTime);
                    if(hill_capture_progress<=0)
                    {
                        KOTHstate = 0;
                        overtime_timer = OVERTIMEtime;
                    }
                }
                else
                {
                    hill_capture_progress = Mathf.Min(hill_capture_progress + 1, pointCaptureTime);
                }
                break;

            case 3:
                if (HillcaptureBalance != 0)
                {
                    hill_capture_progress = Mathf.Clamp(hill_capture_progress + Mathf.Sign(HillcaptureBalance), -pointCaptureTime, pointCaptureTime);
                    if (hill_capture_progress >= 0)
                    {
                        KOTHstate = 0;
                        OvertimeUI.gameObject.SetActive(false);
                    }
                }
                else
                {
                    hill_capture_progress = Mathf.Min(hill_capture_progress - 1, pointCaptureTime);
                }
                overtime_timer -= teamRightContestants == 0 ? 1 : 0;
                if(overtime_timer <= 0)
                {
                    if (serverManager != null)
                    {
                        serverManager.CompleteGame(true);
                    }
                }
                break;

            case 4:
                if (HillcaptureBalance != 0)
                {
                    hill_capture_progress = Mathf.Clamp(hill_capture_progress + Mathf.Sign(HillcaptureBalance), -pointCaptureTime, pointCaptureTime);
                    if (hill_capture_progress <= 0)
                    {
                        KOTHstate = 0;
                        OvertimeUI.gameObject.SetActive(false);
                    }
                }
                else
                {
                    hill_capture_progress = Mathf.Min(hill_capture_progress + 1, pointCaptureTime);
                }
                overtime_timer -= teamLeftContestants == 0 ? 1 : 0;
                if (overtime_timer <= 0)
                {
                    if (serverManager != null)
                    {
                        serverManager.CompleteGame(false);
                    }
                }
                break;
            case 5:
                if (HillcaptureBalance != 0)
                {
                    hill_capture_progress = Mathf.Clamp(hill_capture_progress + Mathf.Sign(HillcaptureBalance),-pointCaptureTime, pointCaptureTime);
                    if (hill_capture_progress >= 0)
                    {
                        KOTHstate = 0;
                    }
                }
                break;
            case 6:
                if (HillcaptureBalance != 0)
                {
                    hill_capture_progress = Mathf.Clamp(hill_capture_progress + Mathf.Sign(HillcaptureBalance), -pointCaptureTime, pointCaptureTime);
                    if(hill_capture_progress <= 0)
                    {
                        KOTHstate = 0;
                    }
                }
                break;

            default:
                break;
        }
    }

    private void Update()
    {
        control_Fill_teamLeft.fillAmount = -hill_capture_progress / pointCaptureTime;
        control_Fill_teamRight.fillAmount = hill_capture_progress / pointCaptureTime;

        switch (KOTHstate)
        {
            case 0:
                //var progress = Mathf.Abs(hill_capture_progress);
                controlIndicator.gameObject.SetActive(false);
                break;

            case 1:
                teamA_slider_progress.value = teamA_progress;
                teamA_progress_txt.text = Mathf.FloorToInt(teamA_progress).ToString() + " %";
                controlIndicator.gameObject.SetActive(true);
                break;

            case 2:
                teamB_slider_progress.value = teamB_progress;
                teamB_progress_txt.text = Mathf.FloorToInt(teamB_progress).ToString() + " %";
                controlIndicator.gameObject.SetActive(true);
                break;

            case 3:
                overtime_slider.value = overtime_timer; 
                overtime_timer_txt.text = (overtime_timer/60f).ToString("F2");
                break;

            case 4:
                overtime_slider.value = overtime_timer;
                overtime_timer_txt.text = (overtime_timer / 60f).ToString("F2");
                break;

            case 5:
                break;

            case 6:
                break;

            default:
                break;
        }
    }

    public void TeamCaptureInitiate(ushort teamID,bool enterOrExit)
    {
        //short addedWeight = (short)(((teamID - 1) * 2) - 1);
        if(enterOrExit)
        {
            teamLeftContestants += (short)(teamID == 1 ? 1 : 0);
            teamRightContestants += (short)(teamID == 2 ? 1 : 0);
            if(teamLeftContestants>0 && teamRightContestants>0)
            {
                contestedIcon.gameObject.SetActive(true);
            }
        }
        else
        {
            teamLeftContestants -= (short)(teamID == 1 ? 1 : 0);
            teamRightContestants -= (short)(teamID == 2 ? 1 : 0);
            if (teamLeftContestants == 0 | teamRightContestants == 0)
            {
                contestedIcon.gameObject.SetActive(false);
            }
        }

        //var teamBalance = teamRightContestants - teamLeftContestants;

        if (KOTHstate == 1 && teamRightContestants>0)
        {
            KOTHstate = (ushort)(teamLeftContestants == 0 ? 1 : 5);
        }
        else if(KOTHstate == 2 && teamLeftContestants > 0)
        {
            KOTHstate = (ushort)(teamRightContestants == 0 ? 2 : 6);
        }
        if (KOTHstate == 5 && teamRightContestants == 0)
        {
            KOTHstate = 1;
        }
        else if(KOTHstate == 6 && teamLeftContestants == 0)
        {
            KOTHstate = 2;
        }

    }
    void InitiateOvertimeA()
    {
        KOTHstate = 3;
        OvertimeUI.gameObject.SetActive(true);
        overtime_slider.value = overtime_slider.maxValue;
        overtime_timer_txt.text = OVERTIMEtime.ToString();

    }
    void InitiateOvertimeB()
    {
        KOTHstate = 4;
        OvertimeUI.gameObject.SetActive(true);
        overtime_slider.value = overtime_slider.maxValue;
        overtime_timer_txt.text = OVERTIMEtime.ToString();
    }
    public void ROLLBACKrestore()
    {
        hill_capture_progress = ROLLBACK_hill_capture_progress;
        overtime_timer = ROLLBACK_overtime_timer;
        teamA_progress = ROLLBACK_teamA_progress;
        teamB_progress = ROLLBACK_teamB_progress;
        KOTHstate = ROLLBACK_KOTHstate;
        teamLeftContestants = ROLLBACK_teamLeftContestants;
        teamRightContestants = ROLLBACK_teamRightContestants;
    }

    public void ROLLBACKsave()
    {
        ROLLBACK_hill_capture_progress = hill_capture_progress;
        ROLLBACK_overtime_timer = overtime_timer;
        ROLLBACK_teamA_progress = teamA_progress;
        ROLLBACK_teamB_progress = teamB_progress;
        ROLLBACK_KOTHstate = KOTHstate;
        ROLLBACK_teamLeftContestants = teamLeftContestants;
        ROLLBACK_teamRightContestants = teamRightContestants;
    }

    public void ReturnToMenu()
    {
        GameSyncManager.ClearGameData();
        RapierWorldManager.DestroyWorld();
        SceneManager.LoadScene("MainMenu", LoadSceneMode.Single);
    }

}
