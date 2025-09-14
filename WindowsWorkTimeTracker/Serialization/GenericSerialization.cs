using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using System.Xml;
using WindowsWorkTimeTracker.Util;

namespace WindowsWorkTimeTracker.Serialization
{
    [Obsolete]
    public static class GenericSerialization
    {
        [Obsolete]
        public static void ExportObjectsToXml(string filePath, IEnumerable<object> objects)
        {
            XmlDocument doc = new XmlDocument();
            doc.AppendChild(doc.CreateXmlDeclaration("1.0", "UTF-8", "yes"));
            XmlNode root = GenerateXmlObjectsCollectionRootNode(doc);
            doc.AppendChild(root);

            foreach (object item in objects)
            {
                root.AppendChild(ModelObjectToXml(item, doc));
            }

            doc.Save(filePath);
        }

        private static XmlNode GenerateXmlObjectsCollectionRootNode(XmlDocument targetDocument)
        {
            XmlNode rootNode = targetDocument.CreateElement("ObjectCollectionRoot");
            string description = "This file stores arbitrary object data. Unexpected manual changes in this file may result in unexpected program behaviour.";
            rootNode.AppendAttribute("Description", description);
            return rootNode;
        }

        /// <summary>
        /// Serializes all public properties of types string, int, DateTime, Enum 
        /// and List<string> of an arbitrary object into an XmlNode with the type 
        /// of the object as name of the XmlNode and the properties as XmlAttributes/ChildNodes.
        /// </summary>
        /// <param name="modelObject"></param>
        /// <param name="targetDocument"></param>
        /// <returns></returns>
        public static XmlNode ModelObjectToXml(object modelObject, XmlDocument targetDocument)
        {
            XmlNode xmlNode = targetDocument.CreateElement(modelObject.GetType().ToString());

            Type objectType = modelObject.GetType();
            IEnumerable<PropertyInfo> objectProperties = objectType.GetProperties();

            xmlNode.AppendAttribute("AssemblyQualifiedName", objectType.AssemblyQualifiedName);

            // Append XmlAttributes for all public properties of type string
            foreach (PropertyInfo stringProperty in objectProperties.Where(
                p => p.PropertyType == typeof(string) && p.GetGetMethod() != null))
            {
                xmlNode.AppendAttribute(stringProperty.Name, (string)stringProperty.GetValue(modelObject));
            }

            // Append XmlAttributes for all public properties of type int
            foreach (PropertyInfo integerProperty in objectProperties.Where(
                p => p.PropertyType == typeof(int) && p.GetGetMethod() != null))
            {
                xmlNode.AppendAttribute(integerProperty.Name, integerProperty.GetValue(modelObject).ToString());
            }

            // Append XmlAttributes for all public properties of type bool
            foreach (PropertyInfo integerProperty in objectProperties.Where(
                p => p.PropertyType == typeof(bool) && p.GetGetMethod() != null))
            {
                xmlNode.AppendAttribute(integerProperty.Name, integerProperty.GetValue(modelObject).ToString());
            }

            // Append XmlAttributes for all public DateTime properties
            foreach (PropertyInfo dateTimeProperty in objectProperties.Where(
                p => p.PropertyType == typeof(DateTime) && p.GetGetMethod() != null))
            {
                DateTime property = (DateTime)dateTimeProperty.GetValue(modelObject);
                xmlNode.AppendAttribute(dateTimeProperty.Name, property.ToString());
            }

            // Append XmlAttributes for all public Enum properties
            foreach (PropertyInfo enumProperty in objectProperties.Where(
                p => p.PropertyType.IsEnum && p.GetGetMethod() != null))
            {
                xmlNode.AppendAttribute(enumProperty.Name, enumProperty.GetValue(modelObject).ToString());
            }

            /// Append child XmlNodes for all public properties of type List<string> with 
            /// further child XmlNodes containing the list item values.
            foreach (PropertyInfo stringListProperty in objectProperties.Where(
                p => p.PropertyType == typeof(List<string>) && p.GetGetMethod() != null))
            {
                XmlNode childNode = targetDocument.CreateElement(stringListProperty.Name);
                xmlNode.AppendChild(childNode);
                foreach (string item in (List<string>)stringListProperty.GetValue(modelObject))
                {
                    XmlNode itemNode = targetDocument.CreateElement("Item");
                    itemNode.InnerText = item;
                    childNode.AppendChild(itemNode);
                }
            }

            return xmlNode;
        }
    }
}
