using System;
using System.IO;
using System.Text;
using Newtonsoft.Json;

namespace MojaTuya.Heatmi
{
    public class HeatmiDictionaryStorage
    {
        private readonly object _sync = new object();

        public string FilePath { get; }

        public HeatmiDictionary Dictionary { get; private set; }

        public string LastLoadError { get; private set; }

        public HeatmiDictionaryStorage(string filePath)
        {
            FilePath = Path.GetFullPath(filePath);
        }

        public void Load()
        {
            lock (_sync)
            {
                LastLoadError = null;

                if (File.Exists(FilePath))
                {
                    try
                    {
                        string json = File.ReadAllText(FilePath, Encoding.UTF8);

                        var dictionary = JsonConvert.DeserializeObject<HeatmiDictionary>(json);

                        if (dictionary == null)
                            throw new InvalidDataException("Plik słownika jest pusty.");

                        if (dictionary.SchemaVersion != 1)
                            throw new NotSupportedException("Nieobsługiwana wersja słownika Heatmi.");

                        Dictionary = dictionary;

                        return;
                    }
                    catch (JsonException ex)
                    {
                        LastLoadError = ex.Message;

                        string backupPath = FilePath + "." + DateTime.UtcNow.ToString("yyyyMMddHHmmssfff") + ".corrupted";

                        File.Move(FilePath, backupPath);
                    }
                    catch (InvalidDataException ex)
                    {
                        LastLoadError = ex.Message;

                        string backupPath = FilePath + "." + DateTime.UtcNow.ToString("yyyyMMddHHmmssfff") + ".corrupted";

                        File.Move(FilePath, backupPath);
                    }
                }

                Dictionary = new HeatmiDictionary();

                Save();
            }
        }

        public void Save()
        {
            lock (_sync)
            {
                if (Dictionary == null)
                    throw new InvalidOperationException("Słownik nie został zainicjalizowany.");

                string directory = Path.GetDirectoryName(FilePath);

                System.IO.Directory.CreateDirectory(directory);

                Dictionary.UpdatedAt = DateTime.UtcNow;

                string json = JsonConvert.SerializeObject(Dictionary, Formatting.Indented);

                string tempPath = FilePath + ".tmp";

                File.WriteAllText(tempPath, json, new UTF8Encoding(false));

                if (File.Exists(FilePath))
                    File.Replace(tempPath, FilePath, FilePath + ".bak");
                else
                    File.Move(tempPath, FilePath);
            }
        }
    }
}