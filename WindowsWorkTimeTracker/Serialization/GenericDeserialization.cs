using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using System.Xml;

namespace WindowsWorkTimeTracker.Serialization
{
    [Obsolete]
    public static class GenericDeserialization
    {
        [Obsolete]
        public static bool TryLoadObjectsFromXml(string filePath, out List<object> loadedObjects)
        {
            loadedObjects = null;
            try
            {
                using (FileStream stream = File.Open(filePath, FileMode.Open, FileAccess.Read))
                {
                    XmlDocument doc = new XmlDocument();
                    doc.Load(stream);
                    XmlNode structureRoot = doc.DocumentElement;

                    loadedObjects = new List<object>();

                    foreach (XmlNode child in structureRoot.ChildNodes)
                    {
                        loadedObjects.Add(ModelObjectFromXml(child));
                    }
                }

                return true;
            }
            catch (Exception e)
            {
                Console.WriteLine("Something went wrong while trying to parse file " + filePath + ": " + e.Message);
                loadedObjects = null;
                return false;
            }
        }

        /// <summary>
        /// Tries to instanciate an object of the type specified by the XmlNode's name,
        /// then tries to populate all public string and int properties that are present as XmlAttributes
        /// in the XmlNode and all List(string) and List(int) properties that are present as ChildNodes with
        /// further ChildNodes with name "Item" and string or int values in the InnerText.
        /// </summary>
        /// <param name="xmlNode"></param>
        /// <returns></returns>
        public static object ModelObjectFromXml(XmlNode xmlNode, Type objectType = null)
        {
            Type targetType = null;

            if (objectType != null)
            {
                targetType = objectType;
            }
            else
            {
                try
                {
                    targetType = Type.GetType(xmlNode.Attributes["AssemblyQualifiedName"].Value.ToString());
                }
                catch
                {
                    targetType = Type.GetType(xmlNode.Name);
                }
            }
            object modelObject = Activator.CreateInstance(targetType);

            IEnumerable<PropertyInfo> objectProperties = targetType.GetProperties();

            // Populate public string properties where applicable
            foreach (PropertyInfo property in objectProperties.Where(
                p => p.PropertyType == typeof(string) && p.GetSetMethod() != null))
            {
                if (xmlNode.Attributes[property.Name] != null)
                {
                    property.SetValue(modelObject, xmlNode.Attributes[property.Name].Value);
                }
            }

            // Populate public int properties where applicable
            foreach (PropertyInfo property in objectProperties.Where(
                p => p.PropertyType == typeof(int) && p.GetSetMethod() != null))
            {
                if (xmlNode.Attributes[property.Name] != null)
                {
                    property.SetValue(modelObject, int.Parse(xmlNode.Attributes[property.Name].Value.ToString()));
                }
            }

            // Populate public bool properties where applicable
            foreach (PropertyInfo property in objectProperties.Where(
                p => p.PropertyType == typeof(bool) && p.GetSetMethod() != null))
            {
                if (xmlNode.Attributes[property.Name] != null)
                {
                    property.SetValue(modelObject, bool.Parse(xmlNode.Attributes[property.Name].Value.ToString()));
                }
            }

            // Populate public List<string> properties where applicable
            foreach (PropertyInfo stringListProperty in objectProperties.Where(
                p => p.PropertyType == typeof(List<string>) && p.GetSetMethod() != null))
            {
                if (xmlNode.SelectSingleNode(stringListProperty.Name) != null
                    && xmlNode.SelectSingleNode(stringListProperty.Name).SelectNodes("Item").Count > 0)
                {
                    List<string> stringList = new List<string>();

                    foreach (XmlNode childNode in
                        xmlNode.SelectSingleNode(stringListProperty.Name).SelectNodes("Item"))
                    {
                        stringList.Add(childNode.InnerText);
                    }

                    stringListProperty.SetValue(modelObject, stringList);
                }
            }

            // Populate public List<int> properties where applicable
            foreach (PropertyInfo intListProperty in objectProperties.Where(
                p => p.PropertyType == typeof(List<int>) && p.GetSetMethod() != null))
            {
                if (xmlNode.SelectSingleNode(intListProperty.Name) != null
                    && xmlNode.SelectSingleNode(intListProperty.Name).SelectNodes("Item").Count > 0)
                {
                    List<int> intList = new List<int>();

                    foreach (XmlNode childNode in
                        xmlNode.SelectSingleNode(intListProperty.Name).SelectNodes("Item"))
                    {
                        intList.Add(int.Parse(childNode.InnerText));
                    }

                    intListProperty.SetValue(modelObject, intList);
                }
            }

            // Populate public DateTime properties where applicable
            foreach (PropertyInfo dateTimeProperty in objectProperties.Where(
                p => p.PropertyType == typeof(DateTime) && p.GetSetMethod() != null))
            {
                if (xmlNode.Attributes[dateTimeProperty.Name] != null)
                {
                    dateTimeProperty.SetValue(modelObject, DateTime.Parse(xmlNode.Attributes[dateTimeProperty.Name].Value.ToString()));
                }
            }

            // Populate public DateTime properties where applicable
            foreach (PropertyInfo enumProperty in objectProperties.Where(
                p => p.PropertyType.IsEnum && p.GetSetMethod() != null))
            {
                if (xmlNode.Attributes[enumProperty.Name] != null)
                {
                    enumProperty.SetValue(modelObject, Enum.Parse(enumProperty.PropertyType, xmlNode.Attributes[enumProperty.Name].Value.ToString()));
                }
            }

            return modelObject;
        }
    }
}
