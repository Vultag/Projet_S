using UnityEngine;
using UnityEngine.U2D;

public class Rope : MonoBehaviour
{
    private SpriteShapeController ropeSprite;

    [SerializeField]
    private GameObject ropeStartObj;
    [SerializeField]
    private GameObject ropeEndObj;

    private void Start()
    {
        ropeSprite = GetComponent<SpriteShapeController>(); 
        ropeSprite.spline.SetPosition(0, transform.InverseTransformPoint(transform.position));
    }

    void Update()
    {
        Vector3 localPosStart = transform.InverseTransformPoint(ropeEndObj.transform.position);
        Vector3 localPosEnd = transform.InverseTransformPoint(ropeEndObj.transform.position);
        Vector3 startPos0 = ropeSprite.spline.GetPosition(0);
        Vector3 startPos1 = ropeSprite.spline.GetPosition(0);
        if (ropeStartObj!=null)
        {
            localPosStart = transform.InverseTransformPoint(ropeStartObj.transform.position);
            if ((localPosEnd - startPos1).sqrMagnitude > 0.0001f)
            {
                ropeSprite.spline.SetPosition(1, localPosEnd);
                ropeSprite.RefreshSpriteShape();
            }
        }

        if ((localPosStart - startPos0).sqrMagnitude > 0.0001f)
        {
            ropeSprite.spline.SetPosition(1, localPosStart);
        }
        ropeSprite.RefreshSpriteShape();
    }
}
