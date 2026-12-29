#if UNITY_ANDROID
using System.IO;
using System.Xml;
using UnityEditor.Android;

namespace IMS.EditorTools
{
    /// <summary>The game works offline and sends nothing, so the finished manifest must not ask for the network.</summary>
    public sealed class AndroidManifestCleaner : IPostGenerateGradleAndroidProject
    {
        private const string AndroidNs = "http://schemas.android.com/apk/res/android";
        private const string ToolsNs = "http://schemas.android.com/tools";

        public int callbackOrder { get { return 100; } }

        public void OnPostGenerateGradleAndroidProject(string path)
        {
            string file = Path.Combine(path, "src/main/AndroidManifest.xml");
            var doc = new XmlDocument();
            doc.Load(file);
            XmlElement root = doc.DocumentElement;
            foreach (string name in new[] { "android.permission.INTERNET", "android.permission.ACCESS_NETWORK_STATE" })
            {
                foreach (XmlNode node in root.SelectNodes("uses-permission"))
                {
                    if (((XmlElement)node).GetAttribute("name", AndroidNs) == name)
                    {
                        root.RemoveChild(node);
                    }
                }
                XmlElement remove = doc.CreateElement("uses-permission");
                remove.SetAttribute("name", AndroidNs, name);
                remove.SetAttribute("node", ToolsNs, "remove");
                root.AppendChild(remove);
            }
            doc.Save(file);
        }
    }
}
#endif
