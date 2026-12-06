#ifndef TCARD_ACTION_GLOW_PROFILE_INCLUDED
#define TCARD_ACTION_GLOW_PROFILE_INCLUDED

float CardActionGlowAlpha(float distance, float blur, float lineWidth, float strength)
{
    // Shared with the lowlight exclusion. Compress the outward Gaussian profile
    // continuously from the edge, keeping the inner illumination and fine rim.
    float outside = max(0, distance) / max(.001, blur);
    float gradientDistance = distance + max(0, distance) * (1.35 * outside / (1 + outside));
    float spread = gradientDistance * gradientDistance / max(.001, blur * blur);
    float broad = exp(-spread / 1.44) * .43;
    float mid = exp(-spread / .5625) * .40;
    float narrow = exp(-spread / .16) * .30;
    float rim = exp(-distance * distance / max(.001, lineWidth * lineWidth)) * .60;
    return saturate((broad + mid + narrow + rim) * strength);
}

#endif
