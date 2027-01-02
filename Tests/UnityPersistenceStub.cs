// Minimal Unity persistence shim for the standalone .NET simulation tests.
// Unity builds use UnityEngine's real Application and JsonUtility instead.
using System.IO;
using System.Text.Json;

namespace UnityEngine
{
    public static class Application
    {
        public static string persistentDataPath => Path.GetTempPath();
    }
    public static class JsonUtility
    {
        static readonly JsonSerializerOptions Options=new JsonSerializerOptions { IncludeFields=true };
        public static string ToJson(object data, bool pretty=false) => JsonSerializer.Serialize(data,Options);
        public static T FromJson<T>(string json) => JsonSerializer.Deserialize<T>(json,Options);
    }
}
