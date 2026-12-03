using System.IO;
using System.Xml.Serialization;
using Newtonsoft.Json;
using UnityEngine;

public static class LocalisationSerializator
{
    // Json

    public static void WriteToJson(LocalisationKey[] keys_) { WriteToJson(keys_, Application.dataPath + "/translation.json"); }

    public static void WriteToJson(LocalisationKey[] keys_, string path_)
    {
        Debug.Log("WriteToJson() invoked. keys_.Length: " + keys_.Length);

        File.WriteAllText
        (
            path_
            ,
            JsonConvert.SerializeObject
            (keys_, Formatting.Indented,
                new JsonSerializerSettings()
                {
                    ReferenceLoopHandling = ReferenceLoopHandling.Ignore
                }
            )
        );

        Debug.Log("Keys was serialized.");
    }

    public static LocalisationKey[] ReadFromJson() { return ReadFromJson(Application.dataPath + "/translation.json"); }

    public static LocalisationKey[] ReadFromJson(string path_)
    {
        Debug.Log("ReadFromJson() invoked.");

        LocalisationKey[] keys_ = JsonConvert.DeserializeObject<LocalisationKey[]>(File.ReadAllText(path_));
        Debug.Log("Keys was deserialized. Keys length: " + keys_.Length);

        return keys_;
    }

    // XML

    public static void WriteToXML(LocalisationKey[] keys_) { WriteToXML(keys_, Application.dataPath + "/translation.xml"); }

    public static void WriteToXML(LocalisationKey[] keys_, string path_)
    {
        Debug.Log("WriteToXML() invoked. keys_.Length: " + keys_.Length);
        XmlSerializer xmlSerializer = new XmlSerializer(typeof(LocalisationKey[]));
        Debug.Log("Path: " + path_);
        using (TextWriter writer = new StreamWriter(path_))
        {
            xmlSerializer.Serialize(writer, keys_);
        }

        Debug.Log("Keys was serialized.");
    }

    public static LocalisationKey[] ReadFromXML() { return ReadFromXML(Application.dataPath + "/translation.xml"); }

    public static LocalisationKey[] ReadFromXML(string path_)
    {
        Debug.Log("ReadFromXML() invoked.");
        XmlSerializer xmlSerializer = new XmlSerializer(typeof(LocalisationKey[]));
        FileStream fs = new FileStream(path_, FileMode.Open);
        LocalisationKey[] keys_ = null;

        if (fs.CanRead)
        {
            keys_ = xmlSerializer.Deserialize(fs) as LocalisationKey[];
            Debug.Log("Keys was deserialized. keys_.Length: " + keys_.Length);
        }
        else return null;

        fs.Close();

        return keys_;
    }
}
