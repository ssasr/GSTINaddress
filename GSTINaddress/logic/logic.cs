using System;
using System.Data;
using System.Net.Http;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

using Newtonsoft.Json.Linq;
//using System.Threading;


namespace GSTINaddress.logic
{
    public static class Logic
    {
        private static readonly HttpClient client = new HttpClient();
        public static async Task<DataTable> GetData(DataTable dt,int rowCount)
        {
            // Ensure data table has an "address" column
            if (!dt.Columns.Contains("address"))
            {
                dt.Columns.Add("address", typeof(string));
            }
            var result = dt.AsEnumerable()
            .Where(r =>
                r.IsNull("legalname") ||
                string.IsNullOrWhiteSpace(r["legalname"]?.ToString())
            )
            .Take(rowCount);
            DataTable newdt = result.Any()
            ? result.CopyToDataTable()
            : dt.Clone();
            Console.WriteLine($"Processing {newdt.Rows.Count} rows (limited to {rowCount} for testing).");
            //DataTable newdt = new DataTable();
            //newdt = dt.AsEnumerable()
            //            .Take(rowCount)
            //            .CopyToDataTable();

            // here i want to limit loop to 5 rows for testing, you can remove this condition to process all rows

            foreach (DataRow row in newdt.Rows)
            //foreach (DataRow row in dt.Rows)  //now looping through original dt to process all rows, but you can keep using newdt if you want to limit to rowCount
            {

                //waiting for 1 second before each API call to avoid hitting rate limits
                await Task.Delay(300);
                string gstid = row["gstin"]?.ToString();
                if (!string.IsNullOrWhiteSpace(gstid) && !string.Equals(gstid, "gstin", StringComparison.OrdinalIgnoreCase))
                {
                    // Await the async method and write the returned address into the data table
                    List<string>? rowList = await GetDetails(gstid);
                    if (rowList != null && rowList.Count >= 3)
                    {
                        row["legalname"] = rowList[0];
                        row["tradename"] = rowList[1];
                        row["address"] = rowList[2];
                    }
                }
                    else
                    {
                        Console.WriteLine($"Skipping invalid GSTIN: {gstid}");
                }
                
            }

            return newdt;
            //return dt;
        }
        
        // Returns the fetched address or null on failure
        public static async Task<List<String>?> GetDetails(string gstin)
        {
            if (string.IsNullOrWhiteSpace(gstin))
                return null;

            string baseUrl = @$"https://cleartax.in/f/compliance-report/{gstin}/?captcha_token=0cAFcWeA6GvAFlY6nkXy27kJ_0UKPpSbUBgaEzKd-wHtoszPZ8MS9E1SAOE0fMfJHgPtiWS5W1MPTam6FVGbtqbyfT4ALf2yAAYNZ4H1g26WpXGy9mKdins-ejE9TpcL7KmV2KO0MTgaUJ5wW3N_FSets3X1HAbrOinb4KaOK4rPeJOAGrcbm0QR3GAN0X_WUtYm4SpTIyLWk08FFXxGeCohK6GBTLA1upnqz56FP4ADfTnu1DcQenCF_3qPdYkvgNGifNygZ7eH0_d5-CNSKHL6cndAG3KXz1pGuBnNYKbS150RMhwHgDxBBmVOIqRb-uceHKGWc4sPNEukLTTbrgTnPia1ZkAxnSqFS65Z20zd99DKo4XOpngJP1V9WmvlI0bWPPzN4RDiJuuhdJ5SHlvCWrX5Fyrw_gCnJW8UQ-0RBj7yCyRC1RWHVNSBinhabDx93tP0G3LsyYBbDMsVZoE3G4mYzA8GPb52ZB2T7oUQYMA5Qf_jxD0wUVwxY3nl0ruBSTnlYz5m6aoqAhYAFY1sgFLi-Pz2ZVoTj6GmQJE22zGZ_k9qHuRPTZOlqmouS50w_oKczNr_kKS7TPxaiPofIHRi1x-zpPJAr-2_A8F4qNJWDGI5UKFXGnalIypsKZ6yvqXjypp4hhrjF29VVYV6xoUrw5Hc2sOvjDkZBWZGElvZMbj5UNSLugssPfTmbDHaIG4lSmgU6NZXD5N1QS8VUtP6ICiK8reUeLx2rYAhh85KLlIQcMTTy4NHJRMssU5IrRG8bC6WsDtRb56sl3TXm1-Wuqe5Ub57601I6ncuxpCa3_HggPpuCNRjwnusYnz98qk6GqaDNqIc17fElRfwxrP4_k9Ygg3Cg3h6l-cajKTUpUcIsvbeIElUSZqTzJbjIJtMGJ_42GCtsb_QcdWn-WK6q5w7r9XQsuwrconI9XV778vTy7d86lTweBvs6h_Pp4Q71FHh2pXxkcrZbS-xGYPkPpd0DWJ6U3DiqLd9g2CB3qqzNqtbiWHz9WLso12QfbmvErruK6obNcjtNfYRHHm5APndgURoohg7rrAo7RE2WM9HO9DrsadQwKNeCgq0kWgqTQWw1c0FMkx1MIJFiJUiAaWy8Yr-b6V1nTjMdvDnCA7NgJxHehXlteFrdlobTh1vJvoUJmNzqGqB3sd3gVFkBdgcNx-XvY5vuFcPlFepCzdvAiioyfJIqP42YfXTCnxXW4cOTk6-9J1ZVogn8_1JUVxAdlYgOWabJmooloOcCVAxMljZQNEMU8Pq15oiBsybtymEZnTw1K9DTu2n9zjpqfLdC-eMzCyjwKglVkSG78lVQIDxTzxZjXnZgzo4rhXwiGri2lC7kyiYZA1DnKPOwhU24CbP6v6JLmXH7ACWQ-JFG7BREJWT4gXnkzGo3BTVtWlb7TTKKT5Zpjgy3ZTQJUOrsalsoM7MXako1IqAaZe5DO0Az2LTfHd4BWHJf3d0jNgEDdLIhnSXZvkzI-jJhKzLE5IvW24yq6lZjY-RTDWj4vgTbByc3IwEwhoPJI2QmYQ8Ll-RDJXkE2JlbBliDzYBc1SBHK2cQSNCYBlo2GcebOVvc36fd1EVrjaGoXPLd15A-PEd1J9gMWLIzYAiKmGZI9gDzgCzyp5F-CPmWlVhFx1NPuj3nTZvv7mRMPRVP1uMlTdW0g1KUcr-E-yp-f0D9ZdPvdwFBzxr4tB27yjMjsFC-5_LFN_jZwPTnv3ce05KwdLDGla4k8xSyJbJphHR8bA3VjFsnIN3OwpBdzjgsukovrt-AWnGnoVVRKmdJMdB_H3jja8AxsE8ZA2_KBoYbaOq6j-kd7J7ehigZOT1Zs1MBRLBjDWO2h_5ZSplBJsRjX0v10K3vTCRrZKUA61w0AaL2pFSBXo3IzLbFrKleJF3hI4XpSHAoU3RVvYJUa41S2jxYXc5m093xf-WwiTV4QazmG2PI_9tb3wZyirEkVOs8hLadtaz94YfTpKRhWZaII-BsFFSLMbDHXCr9zzDwH6GLGga4WivlMUMvdieUu-21sEIxm4yV5VrqAFZTADUBwAYDemJt297zrwYysDUaXSV1w4DD7GJM6vn3FqGDNRFQId5jHJzHziXfVecWPWenu3_xNwMJBTPS95VuD4DPG0vgSrboJPQG7hoYBIo5lBOk4v1GNg1BZ65LsRw-7KZEakjilUK8BwAzIglIJdHYPnBHfLzsNhH-Uyn63Hq5zfFslcMmK1UakozYc0icnzWdwWZ6RYmgNnVlf6v_G0A3Dhg";

            try
            {
                Console.WriteLine($"Fetching GST details for: {gstin}...");
                var response = await client.GetAsync(baseUrl);
                var content = await response.Content.ReadAsStringAsync();

                if (!response.IsSuccessStatusCode || content.TrimStart().StartsWith("<"))
                {
                    Console.WriteLine($"\n[Error] Status: {response.StatusCode}");
                    Console.WriteLine("The server returned HTML or an error. Check if your API URL or Credentials are correct.");
                    return null;
                }

                // Parse JSON and extract address parts safely
                var jobj = JObject.Parse(content);
                var stj = jobj.SelectToken("taxpayerInfo.stj")?.ToString() ?? string.Empty;
                var ctj = jobj.SelectToken("taxpayerInfo.ctj")?.ToString() ?? string.Empty;
                var address = (stj + " " + ctj).Trim();

                // If desired, you can also log legal/trade names:
                var legalname = jobj.SelectToken("taxpayerInfo.lgnm")?.ToString() ?? string.Empty;
                var tradename = jobj.SelectToken("taxpayerInfo.tradeNam")?.ToString() ?? string.Empty;

                List<string> details = new List<string>();
                

                if (!string.IsNullOrEmpty(address) || !string.IsNullOrEmpty(legalname) || !string.IsNullOrEmpty(tradename))
                {
                    Console.WriteLine("\n--- GST Details Found ---");
                    Console.WriteLine($"Legal Name : {legalname}");
                    Console.WriteLine($"Trade Name : {tradename}");
                    Console.WriteLine($"Address    : {address}");
                    Console.WriteLine("-------------------------");
                    details.Add(legalname);
                    details.Add(tradename);
                    details.Add(address);
                }
                
                return details;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"An error occurred: {ex.Message}");
                return null;
            }
        }
        //// This matches the JSON structure from the API
        //public class GstinResponse
        //{
        //    [JsonPropertyName("legal_name")]
        //    public string LegalName { get; set; } = string.Empty;

        //    [JsonPropertyName("trade_name")]
        //    public string TradeName { get; set; } = string.Empty;

        //    [JsonPropertyName("gstin")]
        //    public string Gstin { get; set; } = string.Empty;

        //    [JsonPropertyName("address")]
        //    public string Address { get; set; } = string.Empty;
        //}
    }
}



