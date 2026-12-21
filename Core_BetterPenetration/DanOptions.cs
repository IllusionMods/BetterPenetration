namespace Core_BetterPenetration
{
    class DanOptions
    {
        public float danLengthSquish;
        public float danGirthSquish;
        public float squishThreshold;
        public float danRadiusScale;
        public float danLengthScale;
        public float danLengthMultiplier = 1f;

        public bool simplifyVaginal;
        public bool simplifyOral;
        public bool simplifyAnal;
        public bool squishOralGirth;
        public bool rotateTamaWithShaft;

        // When the look-at target identifies the orifice (vaginal or anal), only add the dan colliders to that orifice.
        // Set to false to restore the old behaviour of adding them to both orifices when a single dan is in the scene.
#if HS2 || AI
        public bool isolateOrificeColliders = true;
#else
        // Not verified on the other games, so they keep the old behaviour
        public bool isolateOrificeColliders = false;
#endif

        // When the animation stage has no look-at target, leave the penis bones to the animation instead of re-aiming (straightening) them.
        // Set to false to restore the old behaviour of always aiming the penis.
#if HS2 || AI
        public bool disableTargetingWithoutTarget = true;
#else
        // Not verified on the other games, so they keep the old behaviour
        public bool disableTargetingWithoutTarget = false;
#endif

        public bool limitCorrection;
        public float maxCorrection;

        public DanOptions(float danRadiusScale, float danLengthScale,
            float danLengthSquish, float danGirthSquish, float squishThreshold, bool squishOralGirth,
            bool simplifyVaginal, bool simplifyOral, bool simplifyAnal, bool rotateTamaWithShaft, 
            bool limitCorrection, float maxCorrection)
        {
            this.danLengthSquish = danLengthSquish;
            this.danGirthSquish = danGirthSquish;
            this.squishThreshold = squishThreshold;
            this.simplifyVaginal = simplifyVaginal;
            this.simplifyOral = simplifyOral;
            this.simplifyAnal = simplifyAnal;
            this.squishOralGirth = squishOralGirth;
            this.rotateTamaWithShaft = rotateTamaWithShaft;
            this.danRadiusScale = danRadiusScale;
            this.danLengthScale = danLengthScale;
            this.limitCorrection = limitCorrection;
            this.maxCorrection = maxCorrection;
        }

        public DanOptions(float danRadiusScale, float danLengthScale,
            float danLengthSquish, float danGirthSquish, float squishThreshold,
            bool limitCorrection, float maxCorrection)
        {
            this.danLengthSquish = danLengthSquish;
            this.danGirthSquish = danGirthSquish;
            this.squishThreshold = squishThreshold;
            this.danRadiusScale = danRadiusScale;
            this.danLengthScale = danLengthScale;
            simplifyVaginal = true;
            simplifyOral = true;
            simplifyAnal = true;
            squishOralGirth = true;
            rotateTamaWithShaft = true;
            this.limitCorrection = limitCorrection;
            this.maxCorrection = maxCorrection;
        }
    }
}