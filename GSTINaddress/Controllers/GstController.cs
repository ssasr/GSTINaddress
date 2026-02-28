using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using GSTINaddress.models;
using GSTINaddress.logic;
using System.Data;
using System.Runtime.Versioning;
using Microsoft.AspNetCore.Http.HttpResults;
using System.Threading.Tasks;

namespace GSTINaddress.Controllers
{
    [ApiController]
    [Route("[controller]")]
    public class GstController : Controller
    {
        string readPath = @"C:\Users\Wings\Desktop\Work\GSTINaddress\GSTINaddress\GSTINaddress\media\GSTINs-original.xlsx";
        string writePath = @"C:\Users\Wings\Desktop\Work\GSTINaddress\GSTINaddress\GSTINaddress\media\GSTINs.xlsx";

        // GET: gst/address
        [SupportedOSPlatform("windows")]
        [HttpGet("address")]
        public async Task<ActionResult> Address()
        {
            DataTable dt = gstRepository.Readxl(writePath, "Sheet1");
            Console.WriteLine($"DataTable loaded with {dt.Rows.Count} rows. and columns {dt.Columns.Count}");
            
            DataTable newdt = await Logic.GetData(dt,50); // make async if you need to await something
            Console.WriteLine($"New DataTable created with {newdt.Rows.Count} rows and {newdt.Columns.Count} columns.");
            //Console.WriteLine($"New DataTable has {newdt.Rows.Count} rows and {newdt.Columns.Count} columns.");
            //foreach (DataRow row in newdt.Rows)
            //{
            //    Console.WriteLine($"GSTIN: {row["GSTIN"]}, Address: {row["Address"]}, Lname: {row["Address"]}, Tname: {row["Address"]}");
            //}

            gstRepository.Writexl(newdt, writePath, "Sheet1");
            return Ok();
        }
    }
}
