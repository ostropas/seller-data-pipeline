using System.Reflection;

namespace MarketplaceAnalytics;

public static class CsvConverter
{
   public static List<T> CovertFromFile<T>(string data, string itemSeparator = ";", string lineSeparator = "\n") where T : new()
   {
       List<T> resList = new();
       List<string> lines = data.Split(lineSeparator).Skip(1).ToList();
       PropertyInfo[] typeProperties = typeof(T).GetProperties();
       List<PropertyInfo> properties = new List<PropertyInfo>();
       foreach (PropertyInfo typeProperty in typeProperties)
       {
           bool hasIsIdentity = Attribute.IsDefined(typeProperty, typeof(CsvNoReadAttribute));
           if (!hasIsIdentity)
           {
               properties.Add(typeProperty);
           }
       }
       
       Type floatType = typeof(Single);
       Type stringType = typeof(String);
       Type intType = typeof(Int32);
       Type longType = typeof(Int64);
       Type dateTime = typeof(DateTime);
       
       foreach (var line in lines)
       {
           if (string.IsNullOrEmpty(line)) continue;
           string[] items = line.Split(itemSeparator);
           if (items.Length != properties.Count) continue;
           T resItem = new();
           for (int j = 0; j < properties.Count; j++)
           {
               var property = properties[j];
               var item = items[j];
               if (string.IsNullOrEmpty(item)) continue;
               item = item.Replace("\"", "");
               if (property.PropertyType == floatType)
               {
                   if (float.TryParse(item, out float val))
                   {
                       property.SetValue(resItem, val);        
                   }
               } 
               else if (property.PropertyType == stringType)
               {
                   property.SetValue(resItem, item);
               }
               else if (property.PropertyType == intType)
               {
                   if (int.TryParse(item, out int val))
                   {
                       property.SetValue(resItem, val);
                   } 
               }
               else if (property.PropertyType == longType)
               {
                   if (long.TryParse(item, out long val))
                   {
                       property.SetValue(resItem, val);
                   }
               }
               else if (property.PropertyType == dateTime)
               {
                   if (DateTime.TryParse(item, out DateTime val))
                   {
                       property.SetValue(resItem, val);
                   }
               }
           }
           resList.Add(resItem);
       }

       return resList;
   }
}

public class CsvNoReadAttribute : Attribute
{
    
}