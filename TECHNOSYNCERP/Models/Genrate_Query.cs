using System.Text.RegularExpressions;

namespace TECHNOSYNCERP.Models
{
    public class Genrate_Query
    {
        public string GenerateInsertQuery(object dataObject, string tableName, string removableColumn)
        {
            try
            {
                var obj = dataObject;
                var properties = obj.GetType().GetProperties();

                // ✅ Skip nulls + removable/identity column
                var validProperties = properties
                    .Where(p => p.GetValue(obj, null) != null &&
                                !string.Equals(p.Name, removableColumn, StringComparison.OrdinalIgnoreCase))
                    .ToList();

                if (!validProperties.Any())
                    throw new Exception("No valid properties found to insert.");

                string columns = string.Join(", ", validProperties.Select(p => p.Name));
                string values = string.Join(", ", validProperties.Select(p => SanitizeValue(p.GetValue(obj, null))));

                return $"INSERT INTO {tableName} ({columns}) VALUES ({values})";
            }
            catch (Exception ex)
            {
                return ex.ToString();
            }
        }
        public string GenerateInsertUser(object obj, string tableName, string identityColumn)
        {
            var properties = obj.GetType().GetProperties()
                .Where(p => p.Name != identityColumn && p.GetValue(obj) != null)
                .ToList();

            string columnNames = string.Join(", ", properties.Select(p => $"[{p.Name}]"));
            string columnValues = string.Join(", ", properties.Select(p => FormatValue(p.GetValue(obj))));

            string query = $"INSERT INTO {tableName} ({columnNames}) VALUES ({columnValues})";
            return query;
        }
        public string GenerateUpdateUser(
             object dataObject,
             string tableName,
             string conditionColumn,
             dynamic conditionValue,
             string removableColumn)
                {
                    var properties = dataObject.GetType().GetProperties().ToList();

                    // Build SET column list
                    var setList = properties
                        .Where(p => p.Name != removableColumn
                                    && p.Name != conditionColumn  // Skip identity / condition column
                                    && p.GetValue(dataObject) != null)
                        .Select(p => $"[{p.Name}] = {FormatValue(p.GetValue(dataObject))}");

                    string setClause = string.Join(", ", setList);

                    // WHERE clause
                    string whereClause = $"[{conditionColumn}] = {FormatValue(conditionValue)}";

                    return $"UPDATE {tableName} SET {setClause} WHERE {whereClause}";
                }


                private string FormatValue(object value)
                {
                    if (value == null)
                        return "NULL";

                    if (value is DateTime dt)
                        return $"'{dt:yyyy-MM-dd HH:mm:ss}'";

                    if (value is string str)
                        return $"'{str.Replace("'", "''")}'";

                    if (value is bool b)
                        return b ? "1" : "0";

                    return value.ToString();
                }

              public string GenerateUpdateQuery(

                      object dataObject,

                      string tableName,

                      string conditionColumn,

                      dynamic conditionValue,

                      string removeableColumn = ""

                  )

                        {

                            if (dataObject == null)

                                throw new ArgumentNullException(nameof(dataObject));

                            var properties = dataObject.GetType().GetProperties();

                            // Columns that should NEVER be updated

                            var excludedColumns = new HashSet<string>(StringComparer.OrdinalIgnoreCase)

                    { conditionColumn, removeableColumn,
                        "CreatedDate",
                        "CreatedByUId",
                        "CreatedUserID",
                        "CreatedByUName"
                        };

                            var setClauses = new List<string>();

                            foreach (var property in properties)

                            {

                                // Skip excluded columns

                                if (excludedColumns.Contains(property.Name))

                                    continue;

                                var value = property.GetValue(dataObject);

                                // Skip null values

                                if (value == null)

                                    continue;

                                // Skip default DateTime value

                                if (value is DateTime dateValue && dateValue == DateTime.MinValue)

                                    continue;

                                setClauses.Add(

                                    $"{property.Name} = {SanitizeValue(value)}"

                                );

                            }

                            if (!setClauses.Any())

                                throw new InvalidOperationException("No valid fields to update.");

                            string setClause = string.Join(", ", setClauses);

                            string whereClause = $"{conditionColumn} = {SanitizeValue(conditionValue)}";

                            return $"UPDATE {tableName} SET {setClause} WHERE {whereClause}";

                        }

        static string SanitizeValue(object value)
        {
            if (value == null)
                return "NULL";

            switch (value)
            {
                case string s:
                    // ✅ Escape single quotes
                    s = s.Replace("'", "''");
                    return $"'{s}'";

                case DateTime dt:
                    return $"'{dt:yyyy-MM-dd HH:mm:ss}'";

                case DateOnly dOnly:
                    return $"'{dOnly:yyyy-MM-dd}'";

                case TimeOnly tOnly:
                    return $"'{tOnly:HH:mm:ss}'";

                case TimeSpan ts:
                    return $"'{ts:hh\\:mm\\:ss}'";

                case bool b:
                    return b ? "1" : "0";

                default:
                    return value.ToString();
            }
        }
    }

}
