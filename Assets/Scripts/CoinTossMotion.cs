using UnityEngine;

public struct CoinTossPose
{
    public Vector2 center;
    public float diameter, cosine, sine, rollDegrees, arc, time;
    public float depth, angleDegrees, exitProgress;
}

public struct CoinTossShadowPose
{
    public Vector2 center,radii;
    public float opacity,elevation;
}

public static class CoinTossMotion
{
    public static CoinTossShadowPose EvaluateShadow(CoinTossSettings s,CoinTossPose pose)
    {
        if(s.useTarotMotion)
        {
            float tarotSize=Mathf.Max(1,s.endDiameter*Mathf.Max(.1f,s.overallScale));
            float exit=Mathf.SmoothStep(0,1,Mathf.Clamp01(pose.exitProgress/Mathf.Max(.05f,s.collapsePortion)));
            return new CoinTossShadowPose {
                center=new Vector2(216,924*s.restingHeightFromTop)+s.positionOffset+s.shadowOffset*s.overallScale,
                radii=new Vector2(tarotSize*s.shadowWidthRatio*.5f,tarotSize*s.shadowHeightRatio*.5f)*Mathf.Lerp(1,1.25f,pose.arc),
                opacity=s.shadowOpacity*(1-s.airborneShadowFade*pose.arc)*(1-exit),elevation=pose.arc
            };
        }
        float size=Mathf.Max(1,s.endDiameter*Mathf.Max(.1f,s.overallScale));
        float rest=924*s.restingHeightFromTop+s.positionOffset.y;
        float elevation=Mathf.Clamp01((rest-pose.center.y)/Mathf.Max(1,s.jumpHeight));
        return new CoinTossShadowPose
        {
            center=new Vector2(pose.center.x+s.shadowOffset.x,rest+size*.5f+s.shadowOffset.y),
            radii=new Vector2(Mathf.Max(1,size*s.shadowWidthRatio*.5f)*Mathf.Lerp(1,1.35f,elevation),Mathf.Max(1,size*s.shadowHeightRatio*.5f)*Mathf.Lerp(1,1.9f,elevation)),
            opacity=Mathf.Clamp01(s.shadowOpacity)*(1-Mathf.Clamp01(s.airborneShadowFade)*elevation),elevation=elevation
        };
    }

    public static CoinTossPose Evaluate(CoinTossSettings s, float progress, bool butterfly)
    {
        if(s.useTarotMotion) return EvaluateTime(s,Mathf.Clamp01(progress)*Mathf.Max(.1f,s.duration),butterfly);
        float t = Mathf.Clamp01(progress);
        float p = Mathf.Clamp01(t / Mathf.Max(0.001f, s.flightPortion));
        float arc = 4f * p * (1f - p);
        float spin = Mathf.Clamp01(t / Mathf.Max(0.001f, s.spinPortion));
        float brake = Mathf.Clamp(s.brakingStart, 0.1f, 0.99f);
        float denominator = brake + (1f - brake) * 0.5f;
        float u = Mathf.Clamp01((spin - brake) / (1f - brake));
        float phase = spin < brake ? spin / denominator
            : (brake + (1f - brake) * (u - u * u * 0.5f)) / denominator;
        float target = (Mathf.Max(1, s.fullRotations) * 360f + (butterfly ? 0f : 180f)) * Mathf.Deg2Rad;
        float angle = Mathf.Lerp(s.initialFlipDegrees * Mathf.Deg2Rad, target, phase);
        float bounce = 0f;
        if (t > s.flightPortion)
        {
            float b = Mathf.Clamp01((t - s.flightPortion) / Mathf.Max(0.001f, 1f - s.flightPortion));
            bounce = s.bounceHeight * Mathf.Sin(Mathf.PI * b) * (1f - b);
            if (t > s.spinPortion)
            {
                float w = Mathf.Clamp01((t - s.spinPortion) / Mathf.Max(0.001f, 1f - s.spinPortion));
                angle += s.settlingWobbleDegrees * Mathf.Deg2Rad * Mathf.Sin(2f * Mathf.PI * w) * (1f - w) * (1f - w);
            }
        }
        float diameter = Mathf.Lerp(s.startDiameter, s.endDiameter, p * p * (3f - 2f * p))
            / Mathf.Max(0.1f, 1f - Mathf.Clamp(s.perspectiveStrength, 0f, 0.65f) * arc);
        return new CoinTossPose
        {
            center = new Vector2(216f + s.lateralDrift * Mathf.Sin(Mathf.PI * p),
                924f * s.restingHeightFromTop - s.jumpHeight * arc - bounce) + s.positionOffset,
            diameter = Mathf.Max(1f, diameter * Mathf.Max(0.1f, s.overallScale)),
            cosine = Mathf.Cos(angle), sine = Mathf.Sin(angle),
            rollDegrees = s.initialRollDegrees * (1f - p) + s.rollSwayDegrees * Mathf.Sin(Mathf.PI * p),
            arc = arc, time = t * s.duration
        };
    }

    public static CoinTossPose EvaluateTime(CoinTossSettings s,float seconds,bool front)
    {
        float duration=Mathf.Max(.1f,s.duration),u=Mathf.Clamp01(seconds/duration);
        float v=u+Mathf.Clamp(s.apexSlowdown,0,.15f)*Mathf.Sin(2*Mathf.PI*u);
        float p=Mathf.Lerp(Mathf.Clamp01(s.launchProgress),1,v),arc=4*p*(1-p);
        float rotations=Mathf.Max(1,s.fullRotations)*360f;
        float angle;
        if(seconds<=duration) angle=Mathf.Lerp(s.initialFlipDegrees,rotations,v);
        else
        {
            float age=seconds-duration,w=2*Mathf.PI*Mathf.Max(.1f,s.settlingFrequency);
            float omega=(rotations-s.initialFlipDegrees)/duration*(1+s.apexSlowdown*2*Mathf.PI);
            angle=rotations+(omega/w)*(s.settlingWobbleDegrees/20.142f)*Mathf.Exp(-Mathf.Max(0,s.settlingDamping)*age)*Mathf.Sin(w*age);
            // Freeze sub-pixel residual motion once the result has settled.
            if(age>2f)angle=rotations;
        }
        if(!front)angle+=180;
        float rad=angle*Mathf.Deg2Rad;
        return new CoinTossPose {
            center=new Vector2(216+s.lateralDrift*Mathf.Sin(Mathf.PI*p),924*s.restingHeightFromTop-s.jumpHeight*arc*s.overallScale)+s.positionOffset,
            diameter=Mathf.Lerp(s.startDiameter,s.endDiameter,v)*s.overallScale,
            cosine=Mathf.Cos(rad),sine=Mathf.Sin(rad),angleDegrees=angle,
            rollDegrees=s.initialRollDegrees+s.rollSwayDegrees*Mathf.Sin(Mathf.PI*p),arc=arc,time=seconds,
            depth=-Mathf.Max(1,s.cameraDistance)*s.depthStrength*arc,
            exitProgress=Mathf.Clamp01((seconds-s.ExitStart)/Mathf.Max(.01f,s.exitSeconds))
        };
    }
}
