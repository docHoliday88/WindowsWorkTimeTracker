using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Data;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using System.Xml;

namespace WindowsWorkTimeTracker.Util
{
    public static class DotNetExtensions
    {
        public static ObservableCollection<T> ToObservableCollection<T>(this IEnumerable<T> enumerable)
        {
            if (enumerable != null)
                return new ObservableCollection<T>(enumerable);
            else
                return null;
        }

        public static string ToGermanFullString(this DateTime dateTimeObject)
        {
            return dateTimeObject.Day + "." + dateTimeObject.Month + "." + dateTimeObject.Year + " " + dateTimeObject.ToLongTimeString();
        }

        public static void AppendAttribute(this XmlNode node, string name, string value)
        {
            if (node == null)
            {
                throw new NullReferenceException("The XmlNode to which an XmlAttribute should be appended cannot be null!");
            }

            XmlAttribute newAttribute = node.OwnerDocument.CreateAttribute(name);
            newAttribute.Value = value;
            node.Attributes.Append(newAttribute);
        }

        public static DataTable ToDataTable<T>(this IEnumerable<T> data)
        {
            PropertyInfo[] properties = typeof(T).GetProperties();
            DataTable dt = new DataTable();
            foreach (PropertyInfo prop in properties)
            {
                dt.Columns.Add(prop.Name);
            }
            foreach (T item in data)
            {
                DataRow row = dt.NewRow();
                foreach (PropertyInfo pdt in properties)
                {
                    object property = pdt.GetValue(item);

                    if (property is IEnumerable<string>)
                        row[pdt.Name] = ((IEnumerable<string>)property).ToEnumerationString();
                    else
                        row[pdt.Name] = property ?? DBNull.Value;
                }
                dt.Rows.Add(row);
            }
            return dt;
        }

        public static string ToEnumerationString(this IEnumerable<string> stringEnumeration)
        {
            string result = "";

            if (stringEnumeration == null)
                return result;
            else
            {
                foreach (string item in stringEnumeration)
                {
                    result += item;

                    if (item != stringEnumeration.Last())
                        result += ", ";
                }
                return result;
            }
        }

        public static string ToCSVLine(this DataRow row, string separator = ";")
        {
            string result = "";
            foreach (DataColumn column in row.Table.Columns)
            {
                result += row[column].ToString();
                if (column != row.Table.Columns[row.Table.Columns.Count - 1])
                    result += separator;
            }
            return result;
        }

        public static void AddRange<T>(this IList<T> enumerable, IEnumerable<T> range)
        {
            foreach(T item in range)
            {
                enumerable.Add(item);
            }
        }
    }
}
