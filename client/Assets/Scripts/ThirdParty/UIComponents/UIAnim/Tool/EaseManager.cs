using System;

namespace UIComponents.UIAnim
{
	public static class EaseManager
	{
        public delegate float EaseFunction(float time, float duration, float overshootOrAmplitude, float period);

        public enum EaseType
        {
            Linear,
            InSine,
            OutSine,
            InOutSine,
            InQuad,
            OutQuad,
            InOutQuad,
            InCubic,
            OutCubic,
            InOutCubic,
            InQuart,
            OutQuart,
            InOutQuart,
            InQuint,
            OutQuint,
            InOutQuint,
            InExpo,
            OutExpo,
            InOutExpo,
            InCirc,
            OutCirc,
            InOutCirc,
            InElastic,
            OutElastic,
            InOutElastic,
            InBack,
            OutBack,
            InOutBack,
            InBounce,
            OutBounce,
            InOutBounce,
        }

        // Fields
        private const float _PiOver2 = 1.570796f;
		private const float _TwoPi = 6.283185f;

		public static EaseFunction m_Linear = Linear;
		public static EaseFunction m_InSine = InSine;
		public static EaseFunction m_OutSine = OutSine;
		public static EaseFunction m_InOutSine = InOutSine;
		public static EaseFunction m_InQuad = InQuad;
		public static EaseFunction m_OutQuad = OutQuad;
		public static EaseFunction m_InOutQuad = InOutQuad;
		public static EaseFunction m_InCubic = InCubic;
		public static EaseFunction m_OutCubic = OutCubic;
		public static EaseFunction m_InOutCubic = InOutCubic;
		public static EaseFunction m_InQuart = InQuart;
		public static EaseFunction m_OutQuart = OutQuart;
		public static EaseFunction m_InOutQuart = InOutQuart;
		public static EaseFunction m_InQuint = InQuint;
		public static EaseFunction m_OutQuint = OutQuint;
		public static EaseFunction m_InOutQuint = InOutQuint;
		public static EaseFunction m_InExpo = InExpo;
		public static EaseFunction m_OutExpo = OutExpo;
		public static EaseFunction m_InOutExpo = InOutExpo;
		public static EaseFunction m_InCirc = InCirc;
		public static EaseFunction m_OutCirc = OutCirc;
		public static EaseFunction m_InOutCirc = InOutCirc;
		public static EaseFunction m_InElastic = InElastic;
		public static EaseFunction m_OutElastic = OutElastic;
		public static EaseFunction m_InOutElastic = InOutElastic;
		public static EaseFunction m_InBack = InBack;
		public static EaseFunction m_OutBack = OutBack;
		public static EaseFunction m_InOutBack = InOutBack;
		public static EaseFunction m_InBounce = InBounce;
		public static EaseFunction m_OutBounce = OutBounce;
		public static EaseFunction m_InOutBounce = InOutBounce;

		public static float Linear(float time, float duration, float overshootOrAmplitude, float period)
		{
			return (time / duration);
		}

		public static float InSine(float time, float duration, float overshootOrAmplitude, float period)
		{
			return (-((float) Math.Cos((double) ((time / duration) * 1.570796f))) + 1f);
		}

		public static float OutSine(float time, float duration, float overshootOrAmplitude, float period)
		{
			return (float) Math.Sin((double) ((time / duration) * 1.570796f));
		}

		public static float InOutSine(float time, float duration, float overshootOrAmplitude, float period)
		{
			return (-0.5f * (((float) Math.Cos((double) ((3.141593f * time) / duration))) - 1f));
		}

		public static float InQuad(float time, float duration, float overshootOrAmplitude, float period)
		{
			return ((time /= duration) *time);
		}

		public static float OutQuad(float time, float duration, float overshootOrAmplitude, float period)
		{
			return (-(time /= duration) * (time - 2f));
		}

		public static float InOutQuad(float time, float duration, float overshootOrAmplitude, float period)
		{
			if ((time /= (duration * 0.5f)) < 1f)
			{
				return ((0.5f * time) * time);
			}
			return (-0.5f * ((--time * (time - 2f)) - 1f));
		}


		public static float InCubic(float time, float duration, float overshootOrAmplitude, float period)
		{
			return (((time /= duration) * time) * time);
		}

		public static float OutCubic(float time, float duration, float overshootOrAmplitude, float period)
		{
			return ((((time = (time / duration) - 1f) * time) * time) + 1f);
		}

		public static float InOutCubic(float time, float duration, float overshootOrAmplitude, float period)
		{
			if ((time /= (duration * 0.5f)) < 1f)
			{
				return (((0.5f * time) * time) * time);
			}
			return (0.5f * ((((time -= 2f) * time) * time) + 2f));
		}

		public static float InQuart(float time, float duration, float overshootOrAmplitude, float period)
		{
			return ((((time /= duration) * time) * time) * time);
		}

		public static float OutQuart(float time, float duration, float overshootOrAmplitude, float period)
		{
			return -(((((time = (time / duration) - 1f) * time) * time) * time) - 1f);
		}

		public static float InOutQuart(float time, float duration, float overshootOrAmplitude, float period)
		{
			if ((time /= (duration * 0.5f)) < 1f)
			{
				return ((((0.5f * time) * time) * time) * time);
			}
			return (-0.5f * (((((time -= 2f) * time) * time) * time) - 2f));
		}

		public static float InQuint(float time, float duration, float overshootOrAmplitude, float period)
		{
			return (((((time /= duration) * time) * time) * time) * time);
		}

		public static float OutQuint(float time, float duration, float overshootOrAmplitude, float period)
		{
			return ((((((time = (time / duration) - 1f) * time) * time) * time) * time) + 1f);
		}

		public static float InOutQuint(float time, float duration, float overshootOrAmplitude, float period)
		{
			if ((time /= (duration * 0.5f)) < 1f)
			{
				return (((((0.5f * time) * time) * time) * time) * time);
			}
			return (0.5f * ((((((time -= 2f) * time) * time) * time) * time) + 2f));
		}

		public static float InExpo(float time, float duration, float overshootOrAmplitude, float period)
		{
			if (time != 0f)
			{
				return (float) Math.Pow(2.0, (double) (10f * ((time / duration) - 1f)));
			}
			return 0f;
		}

		public static float OutExpo(float time, float duration, float overshootOrAmplitude, float period)
		{
			if (time == duration)
			{
				return 1f;
			}
			return (-((float) Math.Pow(2.0, (double) ((-10f * time) / duration))) + 1f);
		}

		public static float InOutExpo(float time, float duration, float overshootOrAmplitude, float period)
		{
			if (time == 0f)
			{
				return 0f;
			}
			if (time == duration)
			{
				return 1f;
			}
			if ((time /= (duration * 0.5f)) < 1f)
			{
				return (0.5f * ((float) Math.Pow(2.0, (double) (10f * (time - 1f)))));
			}
			return (0.5f * (-((float) Math.Pow(2.0, (double) (-10f * --time))) + 2f));
		}

		public static float InCirc(float time, float duration, float overshootOrAmplitude, float period)
		{
			return -(((float) Math.Sqrt((double) (1f - ((time /= duration) * time)))) - 1f);
		}

		public static float OutCirc(float time, float duration, float overshootOrAmplitude, float period)
		{
			return (float) Math.Sqrt((double) (1f - ((time = (time / duration) - 1f) * time)));
		}

		public static float InOutCirc(float time, float duration, float overshootOrAmplitude, float period)
		{
			if ((time /= (duration * 0.5f)) < 1f)
			{
				return (-0.5f * (((float) Math.Sqrt((double) (1f - (time * time)))) - 1f));
			}
			return (0.5f * (((float) Math.Sqrt((double) (1f - ((time -= 2f) * time)))) + 1f));
		}

		public static float InElastic(float time, float duration, float overshootOrAmplitude, float period)
		{
			float num;
			if (time == 0f)
			{
				return 0f;
			}
			if ((time /= duration) == 1f)
			{
				return 1f;
			}
			if (period == 0f)
			{
				period = duration * 0.3f;
			}
			if (overshootOrAmplitude < 1f)
			{
				overshootOrAmplitude = 1f;
				num = period / 4f;
			}
			else
			{
				num = (period / 6.283185f) * ((float) Math.Asin((double) (1f / overshootOrAmplitude)));
			}
			return -((overshootOrAmplitude * ((float) Math.Pow(2.0, (double) (10f * --time)))) * ((float) Math.Sin((double) ((((time * duration) - num) * 6.283185f) / period))));
		}

		public static float OutElastic(float time, float duration, float overshootOrAmplitude, float period)
		{
			float num;
			if (time == 0f)
			{
				return 0f;
			}
			if ((time /= duration) == 1f)
			{
				return 1f;
			}
			if (period == 0f)
			{
				period = duration * 0.3f;
			}
			if (overshootOrAmplitude < 1f)
			{
				overshootOrAmplitude = 1f;
				num = period / 4f;
			}
			else
			{
				num = (period / 6.283185f) * ((float) Math.Asin((double) (1f / overshootOrAmplitude)));
			}
			return (((overshootOrAmplitude * ((float) Math.Pow(2.0, (double) (-10f * time)))) * ((float) Math.Sin((double) ((((time * duration) - num) * 6.283185f) / period)))) + 1f);
		}


		public static float InOutElastic(float time, float duration, float overshootOrAmplitude, float period)
		{
			float num;
			if (time == 0f)
			{
				return 0f;
			}
			if ((time /= (duration * 0.5f)) == 2f)
			{
				return 1f;
			}
			if (period == 0f)
			{
				period = duration * 0.45f;
			}
			if (overshootOrAmplitude < 1f)
			{
				overshootOrAmplitude = 1f;
				num = period / 4f;
			}
			else
			{
				num = (period / 6.283185f) * ((float) Math.Asin((double) (1f / overshootOrAmplitude)));
			}
			if (time < 1f)
			{
				return (-0.5f * ((overshootOrAmplitude * ((float) Math.Pow(2.0, (double) (10f * --time)))) * ((float) Math.Sin((double) ((((time * duration) - num) * 6.283185f) / period)))));
			}
			return ((((overshootOrAmplitude * ((float) Math.Pow(2.0, (double) (-10f * --time)))) * ((float) Math.Sin((double) ((((time * duration) - num) * 6.283185f) / period)))) * 0.5f) + 1f);
		
		}

		public static float InBack(float time, float duration, float overshootOrAmplitude, float period)
		{
			return (((time /= duration) * time) * (((overshootOrAmplitude + 1f) * time) - overshootOrAmplitude));
		}

		public static float OutBack(float time, float duration, float overshootOrAmplitude, float period)
		{
			return ((((time = (time / duration) - 1f) * time) * (((overshootOrAmplitude + 1f) * time) + overshootOrAmplitude)) + 1f);
		}

		public static float InOutBack(float time, float duration, float overshootOrAmplitude, float period)
		{
			if ((time /= (duration * 0.5f)) < 1f)
			{
				return (0.5f * ((time * time) * ((((overshootOrAmplitude *= 1.525f) + 1f) * time) - overshootOrAmplitude)));
			}
			return (0.5f * ((((time -= 2f) * time) * ((((overshootOrAmplitude *= 1.525f) + 1f) * time) + overshootOrAmplitude)) + 2f));
		}

		public static float InBounce(float time, float duration, float overshootOrAmplitude, float period)
		{
			return Bounce.EaseIn(time, duration, overshootOrAmplitude, period);
		}

		public static float OutBounce(float time, float duration, float overshootOrAmplitude, float period)
		{
			return Bounce.EaseOut(time, duration, overshootOrAmplitude, period);
		}

		public static float InOutBounce(float time, float duration, float overshootOrAmplitude, float period)
		{
			return Bounce.EaseInOut(time, duration, overshootOrAmplitude, period);
		}

        public static float Evaluate(EaseType easeType, EaseFunction customEase, float time, float duration, float overshootOrAmplitude, float period)
		{
			switch (easeType)
			{
			case EaseType.Linear:
				return m_Linear(time, duration, overshootOrAmplitude, period);
			case EaseType.InSine:
				return m_InSine(time, duration, overshootOrAmplitude, period);
			case EaseType.OutSine:
				return m_OutSine(time, duration, overshootOrAmplitude, period);
			case EaseType.InOutSine:
				return m_InOutSine(time, duration, overshootOrAmplitude, period);
			case EaseType.InQuad:
				return m_InQuad(time, duration, overshootOrAmplitude, period);
			case EaseType.OutQuad:
				return m_OutQuad(time, duration, overshootOrAmplitude, period);
			case EaseType.InOutQuad:
				return m_InOutQuad(time, duration, overshootOrAmplitude, period);
			case EaseType.InCubic:
				return m_InCubic(time, duration, overshootOrAmplitude, period);
			case EaseType.OutCubic:
				return m_OutCubic(time, duration, overshootOrAmplitude, period);
			case EaseType.InOutCubic:
				return m_InOutCubic(time, duration, overshootOrAmplitude, period);
			case EaseType.InQuart:
				return m_InQuart(time, duration, overshootOrAmplitude, period);
			case EaseType.OutQuart:
				return m_OutQuart(time, duration, overshootOrAmplitude, period);
			case EaseType.InOutQuart:
				return m_InOutQuart(time, duration, overshootOrAmplitude, period);
			case EaseType.InQuint:
				return m_InQuint(time, duration, overshootOrAmplitude, period);
			case EaseType.OutQuint:
				return m_OutQuint(time, duration, overshootOrAmplitude, period);
			case EaseType.InOutQuint:
				return m_InOutQuint(time, duration, overshootOrAmplitude, period);
			case EaseType.InExpo:
				return m_InExpo(time, duration, overshootOrAmplitude, period);
			case EaseType.OutExpo:
				return m_OutExpo(time, duration, overshootOrAmplitude, period);
			case EaseType.InOutExpo:
				return m_InOutExpo(time, duration, overshootOrAmplitude, period);
			case EaseType.InCirc:
				return m_InCirc(time, duration, overshootOrAmplitude, period);
			case EaseType.OutCirc:
				return m_OutCirc(time, duration, overshootOrAmplitude, period);
			case EaseType.InOutCirc:
				return m_InOutCirc(time, duration, overshootOrAmplitude, period);
			case EaseType.OutElastic:
				return m_OutElastic(time, duration, overshootOrAmplitude, period);
			case EaseType.InOutElastic:
				return m_InOutElastic(time, duration, overshootOrAmplitude, period);
			case EaseType.InBack:
				return m_InBack(time, duration, overshootOrAmplitude, period);
			case EaseType.OutBack:
				return m_OutBack(time, duration, overshootOrAmplitude, period);
			case EaseType.InOutBack:
				return m_InOutBack(time, duration, overshootOrAmplitude, period);
			case EaseType.InBounce:
				return m_InBounce(time, duration, overshootOrAmplitude, period);

			case EaseType.OutBounce:
				return m_OutBounce(time, duration, overshootOrAmplitude, period);

			case EaseType.InOutBounce:
				return m_InOutBounce(time, duration, overshootOrAmplitude, period);

			}
			return m_Linear(time, duration, overshootOrAmplitude, period);
		}

		public static EaseFunction ToEaseFunction(EaseType ease)
		{
			switch (ease)
			{
			case EaseType.Linear:
				return m_Linear;
			case EaseType.InSine:
				return m_InSine;
			case EaseType.OutSine:
				return m_OutSine;
			case EaseType.InOutSine:
				return m_InOutSine;
			case EaseType.InQuad:
				return m_InQuad;
			case EaseType.OutQuad:
				return m_OutQuad;
			case EaseType.InOutQuad:
				return m_InOutQuad;
			case EaseType.InCubic:
				return m_InCubic;
			case EaseType.OutCubic:
				return m_OutCubic;
			case EaseType.InOutCubic:
				return m_InOutCubic;
			case EaseType.InQuart:
				return m_InQuart;
			case EaseType.OutQuart:
				return m_OutQuart;
			case EaseType.InOutQuart:
				return m_InOutQuart;
			case EaseType.InQuint:
				return m_InQuint;
			case EaseType.OutQuint:
				return m_OutQuint;
			case EaseType.InOutQuint:
				return m_InOutQuint;
			case EaseType.InExpo:
				return m_InExpo;
			case EaseType.OutExpo:
				return m_OutExpo;
			case EaseType.InOutExpo:
				return m_InOutExpo;
			case EaseType.InCirc:
				return m_InCirc;
			case EaseType.OutCirc:
				return m_OutCirc;
			case EaseType.InOutCirc:
				return m_InOutCirc;
			case EaseType.OutElastic:
				return m_OutElastic;
			case EaseType.InOutElastic:
				return m_InOutElastic;
			case EaseType.InBack:
				return m_InBack;
			case EaseType.OutBack:
				return m_OutBack;
			case EaseType.InOutBack:
				return m_InOutBack;
			case EaseType.InBounce:
				return m_InBounce;

			case EaseType.OutBounce:
				return m_OutBounce;

			case EaseType.InOutBounce:
				return m_InOutBounce;

			}
			return m_Linear;
		}
	}
}