using UnityEngine;

namespace UnityAvatar.Systems {
    [CreateAssetMenu(menuName = "UnityAvatar/AppConfig")]
    public class AppConfig : ScriptableObject {
        public string ServerUrl = "ws://localhost:8080";
    }
}
