using RoR2;
using UnityEngine;
using MSU;
using UnityEngine.Networking;
using SS2.UI;
using SS2;
using static SS2.UI.WeatherBarController;

namespace EntityStates.Events
{
    // Remap weather bar scroll value. used during calm to make it more pleasant when transitioning to rain
    public class RemapWeatherBar : EntityState
    {
        private static float remapIn = .03f; // the final 3% of (actual) scroll
        private static float remapOut = .15f; // will be made to look like the final 15% of scroll
        // and the first 97% of scroll will be made to look like the first 85% of scroll

        int stormLevel = -1;
        public override void OnEnter()
        {
            base.OnEnter();

            if (stormLevel == -1)
            {
                stormLevel = StormController.instance.currentLevel;
            }

            WeatherBarController.calcScroll += CalculateScroll;
        }
        public override void OnExit()
        {
            base.OnExit();

            WeatherBarController.calcScroll -= CalculateScroll;
        }

        private void CalculateScroll(ref float scroll, float deltaTime)
        {
            
            float cutoffIn = 1f - remapIn;
            float cutoffOut = 1f - remapOut;
            if (scroll < cutoffIn)
            {
                // 0%-97% becomes 0%-85%
                scroll = Util.Remap(scroll, 0f, cutoffIn, 0f, cutoffOut);
            }
            else if (scroll >= cutoffIn)
            {
                // 97%-100% becomes 85%-100%
                scroll = Util.Remap(scroll, cutoffIn, 1f, cutoffOut, 1f);
            }

            scroll += stormLevel;
        }
    }

    // replace the default scrolling of WeatherBarController with fancy animated values and noise. This runs on the StormController object, not the weather bar itself.
    public class AnimateWeatherBar : EntityState
    {
        public static AnimationCurve movementCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
        private static float maxMovementDuration = 5f;
        private static float minMovementDuration = 3f;
        private float movementDuration;

        private static float maxSlowdownDuration = 2f;
        private static float minSlowdownDuration = 1f;
        private float slowdownDuration;

        private static float maxFractionStart = 0.45f;
        private static float minFractionStart = 0.25f;
        private float fractionStart;

        private static float maxFractionEnd = 0.7f;
        private static float minFractionEnd = 0.6f;
        private float fractionEnd;

        private static bool enableNoise = true;
        private static float perlinNoiseCutoffMax = 1f;
        private static float perlinNoiseCutoffMin = 0f;
        private static float perlinNoiseStrength = 0.2f;
        private static float perlinNoiseFrequency = 0.2f;
        private static float perlinY = 6.7f;

        private enum SubState
        {
            SlowDown,
            MoveFast,
            Idle,
        }
        private SubState subState;
        private float stopwatch;
        public float noiseAge;
        public float scrollStart;

        public float? targetDuration;
        private float timeMultiplier = 1f;

        public int stormLevel = -1;
        private float calculatedScroll;

        // serialize the randomized values
        public override void OnSerialize(NetworkWriter writer)
        {
            writer.Write(movementDuration);
            writer.Write(slowdownDuration);
            writer.Write(fractionStart);
            writer.Write(fractionEnd);
        }
        public override void OnDeserialize(NetworkReader reader)
        {
            movementDuration = reader.ReadSingle();
            slowdownDuration = reader.ReadSingle();
            fractionStart = reader.ReadSingle();
            fractionEnd = reader.ReadSingle();
        }
        public override void OnEnter()
        {
            base.OnEnter();

            WeatherBarController.calcScroll += CalculateScroll;
            // normally passed in from state constructor. use storm controller value otherwise
            if (stormLevel == -1)
            {
                stormLevel = StormController.instance.currentLevel;
            }

            if (isAuthority)
            {
                movementDuration = UnityEngine.Random.Range(minMovementDuration, maxMovementDuration);
                slowdownDuration = UnityEngine.Random.Range(minSlowdownDuration, maxSlowdownDuration);
                fractionStart = UnityEngine.Random.Range(minFractionStart, maxFractionStart);
                fractionEnd = UnityEngine.Random.Range(minFractionEnd, maxFractionEnd);
            }

            timeMultiplier = 1f;
            if (targetDuration.HasValue)
            {
                float baseDuration = slowdownDuration + movementDuration;
                timeMultiplier = targetDuration.Value / baseDuration;
            }

            if (scrollStart == 0)
            {
                fractionStart = 0;
                subState = SubState.Idle; // stupid idiot
                                          // when going from calm -> storm 1, skip the animation and just start at 0
                                          // TODO: separate states instead of one biggun
                                          // TODO: just pass values into this state instead of calculating it here!!
            }
        }
        public override void OnExit()
        {
            base.OnExit();

            WeatherBarController.calcScroll -= CalculateScroll;
        }

        // send the current animated scroll value to the next state so it knows where to start from
        public override void ModifyNextState(EntityState nextState)
        {
            if ((nextState is AnimateWeatherBar state))
            {
                state.scrollStart = calculatedScroll;
                state.noiseAge = noiseAge;
            }
        }

        private void CalculateScroll(ref float scroll, float deltaTime)
        {
            if (subState == SubState.SlowDown)
            {
                scroll = scrollStart;
            }
            else if (subState == SubState.MoveFast)
            {
                // Accelerate the scroll bar to the starting point of the next storm level
                float progress = Mathf.Clamp01(stopwatch / movementDuration);
                float curvedProgress = movementCurve.Evaluate(progress);
                // TODO: calculate our own version chargeInCurrentLevel in this state, dont rely on stormcontroller for live values.
                float scrollEnd = stormLevel + Util.Remap(StormController.instance.chargeInCurrentLevel, 0f, 1f, fractionStart, fractionEnd);
                scroll = Mathf.Lerp(scrollStart, scrollEnd, curvedProgress);
            }
            else if (subState == SubState.Idle)
            {
                // Let the scroll bar progress, but remap it
                float remapScrollFraction = Util.Remap(StormController.instance.chargeInCurrentLevel, 0f, 1f, fractionStart, fractionEnd);
                scroll = stormLevel + remapScrollFraction;
            }

            if (enableNoise)
            {
                NoiseValues noiseValues = new NoiseValues
                {
                    cutoffMax = perlinNoiseCutoffMax,
                    cutoffMin = perlinNoiseCutoffMin,
                    frequency = perlinNoiseFrequency,
                    strength = perlinNoiseStrength,
                };
                CalculateNoise(ref noiseValues);

                noiseAge += deltaTime * noiseValues.frequency;
                float noise = Mathf.PerlinNoise(noiseAge, perlinY);
                noise = Util.Remap(noise, noiseValues.cutoffMin, noiseValues.cutoffMax, -1f, 1f);
                noise *= noiseValues.strength;


                //clamp noise so it doesnt go past a segment
                // jank as fuck
                if (subState == SubState.Idle)
                {
                    float scrollMin = stormLevel + Mathf.Epsilon;
                    float scrollMax = stormLevel + 1 - Mathf.Epsilon;
                    float maxPosDelta = Mathf.Min(scrollMax - scroll, noise);
                    float maxNegDelta = Mathf.Max(scrollMin - scroll, noise);
                    noise = Mathf.Clamp(noise, maxNegDelta, maxPosDelta);
                }

                scroll += noise;
            }

            calculatedScroll = scroll;
        }

        private void CalculateNoise(ref WeatherBarController.NoiseValues noise)
        {
            if (subState == SubState.SlowDown)
            {
                // lerp noise speed down to zero in preparation for MoveFast
                float t = (slowdownDuration - stopwatch) / slowdownDuration;
                t = Mathf.Clamp01(t);
                noise.frequency *= t;
            }
            else if (subState == SubState.MoveFast)
            {
                // dont progress noise during MoveFast
                noise.frequency = 0f;
            }
            else if (subState == SubState.Idle)
            {
                // TODO: change noise strength and frequency based on wind and storm level

            }
        }

        public override void FixedUpdate()
        {
            base.FixedUpdate();

            switch (subState)
            {
                case SubState.SlowDown: SlowDownFixedUpdate(); break;
                case SubState.MoveFast: MoveFastFixedUpdate(); break;
                case SubState.Idle: IdleFixedUpdate(); break;
            }
        }

        private void SlowDownFixedUpdate()
        {
            stopwatch += Time.fixedDeltaTime * timeMultiplier;
            if (stopwatch >= slowdownDuration)
            {
                subState = SubState.MoveFast;
                stopwatch = 0f;
            }
        }
        private void MoveFastFixedUpdate()
        {
            stopwatch += Time.fixedDeltaTime * timeMultiplier;
            if (stopwatch >= movementDuration)
            {
                subState = SubState.Idle;
                stopwatch = 0f;
            }
        }
        private void IdleFixedUpdate()
        {
            stopwatch += Time.fixedDeltaTime * timeMultiplier;
        }
    }
}
