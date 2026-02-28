//using Microsoft.AspNetCore.Mvc;
//using System.Data;
//using System.Runtime.Versioning;

//namespace GST.controllers
//{
//    public class HomeController : Controller
//    {
//        public IActionResult Index()
//        {
//            return View();
//        }
//    }
//}



//// coping code from other file in other project

//using System.Data;
//using System.Data.OleDb;

//using System.Runtime.Versioning;
//using System.IO;
//using System;

//namespace GSTINaddress.models
//{
//    public class gstRepository
//    {
//        [SupportedOSPlatform("windows")]
//        public static DataTable ReadExcelXlsx(string filePath, string sheetName)
//        {
//            DataTable dt = new DataTable();
//            if (string.IsNullOrWhiteSpace(filePath) || !File.Exists(filePath))
//            {
//                Console.WriteLine($"File not found: {filePath}");
//                return dt;
//            }
//            string connectionString = $@"Provider=Microsoft.ACE.OLEDB.12.0;Data Source={filePath};Extended Properties=""Excel 12.0 Xml;HDR=YES;IMEX=1;"";";

//            try
//            {
//                using (OleDbConnection conn = new OleDbConnection(connectionString))
//                {
//                    conn.Open();
//                    DataTable schema = conn.GetOleDbSchemaTable(OleDbSchemaGuid.Tables, null);
//                    if (schema == null || schema.Rows.Count == 0)
//                    {
//                        Console.WriteLine("No sheets found in the Excel file or provider could not read the file.");
//                        return dt;
//                    }

//                    string requested = sheetName?.Trim() ?? string.Empty;
//                    string matchedSheet = null;
//                    foreach (DataRow row in schema.Rows)
//                    {
//                        var tableName = row["TABLE_NAME"]?.ToString();
//                        if (string.IsNullOrEmpty(tableName))
//                            continue;

//                        // TABLE_NAME often comes as "Sheet1$" or "'Sheet 1$'"
//                        var normalized = tableName.Trim('\''); // remove surrounding quotes if present
//                        if (string.Equals(normalized, requested + "$", StringComparison.OrdinalIgnoreCase) ||
//                            string.Equals(normalized, requested, StringComparison.OrdinalIgnoreCase))
//                        {
//                            matchedSheet = normalized;
//                            break;
//                        }
//                    }

//                    if (matchedSheet == null)
//                    {
//                        // fallback to first sheet and log available sheets
//                        matchedSheet = schema.Rows[0]["TABLE_NAME"].ToString().Trim('\'');
//                        Console.WriteLine($"Requested sheet \"{sheetName}\" not found. Using first sheet: {matchedSheet}");
//                        Console.WriteLine("Available sheets:");
//                        foreach (DataRow row in schema.Rows)
//                            Console.WriteLine($"  - {row["TABLE_NAME"]}");
//                    }

//                    // Ensure sheet name ends with $
//                    if (!matchedSheet.EndsWith("$"))
//                        matchedSheet = matchedSheet + "$";

//                    string query = $"SELECT * FROM [{matchedSheet}]";

//                    using (OleDbCommand cmd = new OleDbCommand(query, conn))
//                    {
//                        using (OleDbDataAdapter adapter = new OleDbDataAdapter(cmd))
//                        {
//                            adapter.Fill(dt); // Fill the DataTable with data from the Excel sheet
//                        }
//                    }
//                }
//            }
//            catch (Exception ex)
//            {
//                Console.WriteLine($"Error reading Excel file: {ex.Message}");
//            }
//            return dt;
//        }
//    }
//}


