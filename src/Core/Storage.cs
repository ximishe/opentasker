using System;
using System.IO;
using System.Web.Script.Serialization;
using OpenTasker.Model;

namespace OpenTasker.Core
{
    public static class Storage
    {
        private static JavaScriptSerializer CreateSerializer()
        {
            JavaScriptSerializer serializer = new JavaScriptSerializer();
            // Makra mogą mieć setki tysięcy akcji, ustawiamy duży MaxJsonLength
            serializer.MaxJsonLength = int.MaxValue;
            return serializer;
        }

        public static void SaveToFile(string filePath, TaskMacro macro)
        {
            if (macro == null) throw new ArgumentNullException("macro");

            string json = CreateSerializer().Serialize(macro);
            // Zapisujemy w formacie UTF-8 z BOM
            File.WriteAllText(filePath, json, System.Text.Encoding.UTF8);
        }

        public static TaskMacro LoadFromFile(string filePath)
        {
            if (!File.Exists(filePath))
            {
                throw new FileNotFoundException("Plik nie istnieje: " + filePath);
            }

            string json = File.ReadAllText(filePath, System.Text.Encoding.UTF8);
            return CreateSerializer().Deserialize<TaskMacro>(json);
        }

        public static void SaveSequenceToFile(string filePath, MacroSequence sequence)
        {
            if (sequence == null) throw new ArgumentNullException("sequence");

            string json = CreateSerializer().Serialize(sequence);
            File.WriteAllText(filePath, json, System.Text.Encoding.UTF8);
        }

        public static MacroSequence LoadSequenceFromFile(string filePath)
        {
            if (!File.Exists(filePath))
            {
                throw new FileNotFoundException("Plik nie istnieje: " + filePath);
            }

            string json = File.ReadAllText(filePath, System.Text.Encoding.UTF8);
            return CreateSerializer().Deserialize<MacroSequence>(json);
        }
    }
}
