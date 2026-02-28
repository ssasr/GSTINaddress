using ClosedXML.Excel;
using DocumentFormat.OpenXml.Spreadsheet;
using System;
using System.Data;
using System.Data.OleDb;
using System.IO;
using System.Linq;
using System.Runtime.Versioning;

namespace GSTINaddress.models
{
    public class gstRepository
    {
        [SupportedOSPlatform("windows")]
        public static DataTable Readxl(string filePath, string sheetName)
        {
            DataTable dt = new DataTable();
            DataColumn gstin = new DataColumn("gstin", typeof(string));
            gstin.AllowDBNull = false;
            dt.Columns.Add(gstin);
            DataColumn ln = new DataColumn("legalname", typeof(string));
            ln.AllowDBNull = true;
            dt.Columns.Add(ln);
            DataColumn tn = new DataColumn("tradename", typeof(string));
            tn.AllowDBNull = true;
            dt.Columns.Add(tn);
            DataColumn address = new DataColumn("address", typeof(string));
            address.AllowDBNull = true;
            dt.Columns.Add(address);
            string connectionString = $@"Provider=Microsoft.ACE.OLEDB.12.0;Data Source={filePath};Extended Properties=""Excel 12.0 Xml;HDR=YES;IMEX=1;"";";

            try
            {
                using (OleDbConnection conn = new OleDbConnection(connectionString))
                {
                    conn.Open();
                    DataTable schema = conn.GetOleDbSchemaTable(OleDbSchemaGuid.Tables, null);
                    if (schema == null || schema.Rows.Count == 0)
                    {
                        Console.WriteLine("No sheets found in the Excel file or provider could not read the file.");
                        return dt;
                    }

                    string requested = sheetName?.Trim() ?? string.Empty;
                    string matchedSheet = null;
                    foreach (DataRow row in schema.Rows)
                    {
                        var tableName = row["TABLE_NAME"]?.ToString();
                        if (string.IsNullOrEmpty(tableName))
                            continue;

                        // TABLE_NAME often comes as "Sheet1$" or "'Sheet 1$'"
                        var normalized = tableName.Trim('\''); // remove surrounding quotes if present
                        if (string.Equals(normalized, requested + "$", StringComparison.OrdinalIgnoreCase) ||
                            string.Equals(normalized, requested, StringComparison.OrdinalIgnoreCase))
                        {
                            matchedSheet = normalized;
                            break;
                        }
                    }

                    if (matchedSheet == null)
                    {
                        // fallback to first sheet and log available sheets
                        matchedSheet = schema.Rows[0]["TABLE_NAME"].ToString().Trim('\'');
                        Console.WriteLine($"Requested sheet \"{sheetName}\" not found. Using first sheet: {matchedSheet}");
                        Console.WriteLine("Available sheets:");
                        foreach (DataRow row in schema.Rows)
                            Console.WriteLine($"  - {row["TABLE_NAME"]}");
                    }

                    // Ensure sheet name ends with $
                    if (!matchedSheet.EndsWith("$"))
                        matchedSheet = matchedSheet + "$";

                    string query = $"SELECT * FROM [{matchedSheet}]";

                    using (OleDbCommand cmd = new OleDbCommand(query, conn))
                    {
                        using (OleDbDataAdapter adapter = new OleDbDataAdapter(cmd))
                        {
                            adapter.Fill(dt); // Fill the DataTable with data from the Excel sheet
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error reading Excel file: {ex.Message}");
            }
            return dt;
        }



        [SupportedOSPlatform("windows")]
        public static void Writexl(DataTable dt, string filePath, string sheetName)
        {
            if (dt == null)
            {
                Console.WriteLine("DataTable is null. Nothing to write.");
                return;
            }

            if (string.IsNullOrWhiteSpace(filePath))
            {
                Console.WriteLine("Invalid file path.");
                return;
            }

            if (dt.Columns.Count == 0)
            {
                Console.WriteLine("DataTable has no columns. Nothing to write.");
                return;
            }

            // Ensure output directory exists
            try
            {
                var dir = Path.GetDirectoryName(filePath);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                    Directory.CreateDirectory(dir);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Failed to prepare output directory: {ex.Message}");
                return;
            }

            DataTable dtOld = Readxl(filePath, sheetName);
            DataTable newdt = LeftJoin(dtOld, dt);
            Console.WriteLine($"LeftJoin: Created result DataTable with {newdt.Rows.Count} rows and {newdt.Columns.Count} columns.");

            string targetSheet = string.IsNullOrWhiteSpace(sheetName) ? "Sheet1" : sheetName;

            try
            {
                // Filter rows where second column (index 1) has a non-empty value
                var filteredRows = newdt.AsEnumerable()
                                     //.Where(r => newdt.Columns.Count > 1 && r[1] != null && !string.IsNullOrWhiteSpace(r[1].ToString()))
                                     .ToList();

                // Create or open workbook
                using (var workbook = File.Exists(filePath) ? new XLWorkbook(filePath) : new XLWorkbook())
                {
                    // If sheet exists, delete it to replace with new content
                    if (workbook.Worksheets.Any(ws => string.Equals(ws.Name, targetSheet, StringComparison.OrdinalIgnoreCase)))
                    {
                        workbook.Worksheet(targetSheet).Delete();
                    }

                    var worksheet = workbook.AddWorksheet(targetSheet);

                    // Write headers
                    for (int c = 0; c < newdt.Columns.Count; c++)
                    {
                        worksheet.Cell(1, c + 1).Value = newdt.Columns[c].ColumnName;
                    }

                    // Write filtered rows starting at row 2
                    int excelRow = 2;
                    foreach (var row in filteredRows)
                    {
                        for (int c = 0; c < newdt.Columns.Count; c++)
                        {
                            worksheet.Cell(excelRow, c + 1).Value = ClosedXML.Excel.XLCellValue.FromObject(row[c]);
                        }
                        excelRow++;
                    }

                    // Optionally adjust columns to fit content
                    worksheet.ColumnsUsed().AdjustToContents();

                    workbook.SaveAs(filePath);

                    Console.WriteLine($"Writexlsx: wrote {filteredRows.Count} rows to '{targetSheet}' in '{filePath}'.");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error writing Excel file: {ex.Message}");
            }
        }

        public static DataTable LeftJoin(DataTable dt1, DataTable dt2)
        {

            var result = from main in dt1.AsEnumerable()
                         join lookup in dt2.AsEnumerable()
                         on main.Field<string>("gstin")
                         equals lookup.Field<string>("gstin")
                         into grouped
                         from lookup in grouped.DefaultIfEmpty()
                         select new
                         {
                             Gstin = main.Field<string>("gstin"),

                             LegalName = lookup != null
                                 ? lookup.Field<string>("legalname")
                                 : main.Field<string>("legalname"),

                             TradeName = lookup != null
                                 ? lookup.Field<string>("tradename")
                                 : main.Field<string>("tradename"),

                             Address = lookup != null
                                 ? lookup.Field<string>("address")
                                 : main.Field<string>("address")
                         };
            Console.WriteLine($"LeftJoin: Merged {dt1.Rows.Count} rows from dt1 with {dt2.Rows.Count} rows from dt2, resulting in {result.Count()} rows.");

            DataTable resultTable = new DataTable();
            resultTable.Columns.Add("gstin", typeof(string));
            resultTable.Columns.Add("legalname", typeof(string));
            resultTable.Columns.Add("tradename", typeof(string));
            resultTable.Columns.Add("address", typeof(string));

            foreach (var row in result)
            {
                resultTable.Rows.Add(
                    row.Gstin,
                    row.LegalName,
                    row.TradeName,
                    row.Address
                );
            }
            Console.WriteLine($"LeftJoin: Created result DataTable with {resultTable.Rows.Count} rows and {resultTable.Columns.Count} columns.");
            return resultTable;
        }
    }
}


//    var result = from row1 in dt1.AsEnumerable()
//                 join row2 in dt2.AsEnumerable()
//                 on row1[keyColumn] equals row2[keyColumn] into gj
//                 from subrow in gj.DefaultIfEmpty()
//                 select new
//                 {
//                     Row1 = row1,
//                     Row2 = subrow
//                 };
//        DataTable joinedTable = new DataTable();
//            // Add columns from dt1
//            foreach (DataColumn col in dt1.Columns)
//            {
//                joinedTable.Columns.Add(col.ColumnName, col.DataType);
//            }
//// Add columns from dt2 (with prefix to avoid name clashes)
//foreach (DataColumn col in dt2.Columns)
//{
//    if (!joinedTable.Columns.Contains(col.ColumnName))
//        joinedTable.Columns.Add(col.ColumnName, col.DataType);
//    else
//        joinedTable.Columns.Add("dt2_" + col.ColumnName, col.DataType);
//}
//// Fill the joined table
//foreach (var item in result)
//{
//    DataRow newRow = joinedTable.NewRow();
//    // Fill from dt1
//    foreach (DataColumn col in dt1.Columns)
//    {
//        newRow[col.ColumnName] = item.Row1[col];
//    }
//    // Fill from dt2 if exists
//    if (item.Row2 != null)
//    {
//        foreach (DataColumn col in dt2.Columns)
//        {
//            string targetCol = joinedTable.Columns.Contains(col.ColumnName) ? col.ColumnName : "dt2_" + col.ColumnName;
//            newRow[targetCol] = item.Row2[col];
//        }
//    }
//    joinedTable.Rows.Add(newRow);
//}


