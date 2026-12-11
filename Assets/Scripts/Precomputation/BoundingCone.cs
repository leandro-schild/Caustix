using UnityEngine;

public class BoundingCone
{
    public Vector3 axis;
    public float thetaO;
    public float thetaE;

    public BoundingCone Copy()
    {
        return new BoundingCone { axis = axis, thetaO = thetaO, thetaE = thetaE };
    }
    public void GrowToIncludeCone(BoundingCone boundingCone)
    {
        //first cone
        if (axis.sqrMagnitude < 1e-12f)
        {
            axis = boundingCone.axis.normalized;
            thetaO = boundingCone.thetaO;
            thetaE = boundingCone.thetaE;
            return;
        }

        //bounding cone A > bounding cone B
        if (boundingCone.thetaO > thetaO)
        {
            BoundingCone tempBoundingCone = this.Copy();
            axis = boundingCone.axis;
            thetaO = boundingCone.thetaO;
            thetaE = boundingCone.thetaE;
            boundingCone = tempBoundingCone;
        }

        thetaE = Mathf.Max(thetaE, boundingCone.thetaE);

        float thetaD = Mathf.Acos(Mathf.Clamp(Vector3.Dot(axis, boundingCone.axis), -1f, 1f));

        //bounding cone B completely inside bounding cone A
        if (Mathf.Min(thetaD + boundingCone.thetaO, Mathf.PI) <= thetaO)
            return;

        float oldThetaO = thetaO;
        thetaO = (thetaD + thetaO + boundingCone.thetaO) * 0.5f;

        //full sphere cone
        if (thetaO >= Mathf.PI)
        {
            thetaO = Mathf.PI;
            return;
        }

        //rotate axis
        float thetaR = thetaO - oldThetaO;

        Vector3 crossProduct = Vector3.Cross(axis, boundingCone.axis);
        if (crossProduct.sqrMagnitude < 1e-12f)
        {
            crossProduct = Vector3.Cross(axis, new Vector3(14, 76, 52).normalized);
        }
        Vector3 rotationAxis = crossProduct.normalized;

        Quaternion rotation = Quaternion.AngleAxis(thetaR * Mathf.Rad2Deg, rotationAxis);

        axis = rotation * axis;
    }
    public float GetSolidAngle()
    {
        float thetaW = Mathf.Min(thetaO + thetaE, Mathf.PI);

        float sinThetaO = Mathf.Sin(thetaO);
        float cosThetaO = Mathf.Cos(thetaO);

        return Mathf.PI * (2f - 2f * Mathf.Cos(thetaO) + 0.5f * (2f * thetaW * sinThetaO - Mathf.Cos(thetaO - 2f * thetaW) - 2f * thetaO * sinThetaO + cosThetaO));
    }
}
