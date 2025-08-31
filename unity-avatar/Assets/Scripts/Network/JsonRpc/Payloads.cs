using System;

namespace Avatar.Network.JsonRpc
{
    [Serializable]
    public class PosePayload
    {
        public float[] position;
        public float[] rotation_q;
    }

    [Serializable]
    public class AnimPayload
    {
        public string clip;
        public int layer;
        public int crossfade_ms;
    }

    [Serializable]
    public class BlendPayload
    {
        public string name;
        public float value;
        public int duration_ms;
    }
}
