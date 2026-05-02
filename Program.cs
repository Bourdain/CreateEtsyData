using System;
using System.IO;
using System.Net.Http;
using System.Threading.Tasks;
using System.Collections.Generic;
using System.Globalization;
using CsvHelper;
using CsvHelper.Configuration;

namespace CreateEtsyData
{
    class Program
    {
        static async Task Main(string[] args)
        {
            Console.WriteLine("Starting Etsy Data Processor...");

            string csvPath = Path.Combine(Directory.GetCurrentDirectory(), "CSV", "EtsyListingsDownload.csv");
            if (!File.Exists(csvPath))
            {
                Console.WriteLine($"CSV file not found at: {csvPath}");
                return;
            }
            
            string processedDataDir = Path.Combine(Directory.GetCurrentDirectory(), "ProcessedData");
            if (!Directory.Exists(processedDataDir))
            {
                Directory.CreateDirectory(processedDataDir);
            }

            var config = new CsvConfiguration(CultureInfo.InvariantCulture)
            {
                HasHeaderRecord = true,
                BadDataFound = null,
                MissingFieldFound = null
            };

            using var reader = new StreamReader(csvPath);
            using var csv = new CsvReader(reader, config);
            
            var records = csv.GetRecords<dynamic>();
            int listingId = 1;

            using var httpClient = new HttpClient();

            foreach (var row in records)
            {
                var rowDict = (IDictionary<string, object>)row;
                
                // Using a sequential ID since there is no 'Listing ID' column in the CSV.
                string currentListingId = listingId.ToString();
                
                string listingFolder = Path.Combine(processedDataDir, currentListingId);
                if (!Directory.Exists(listingFolder))
                {
                    Directory.CreateDirectory(listingFolder);
                }
                
                // Save Description
                if (rowDict.TryGetValue("DESCRIPTION", out var descObj))
                {
                    string description = descObj?.ToString() ?? "";
                    if (!string.IsNullOrEmpty(description))
                    {
                        await File.WriteAllTextAsync(Path.Combine(listingFolder, "description.txt"), description);
                    }
                }

                // Download Media (Images are in IMAGE1 to IMAGE10 columns)
                for (int i = 1; i <= 10; i++)
                {
                    string imageCol = $"IMAGE{i}";
                    if (rowDict.TryGetValue(imageCol, out var imgObj))
                    {
                        string imageUrl = imgObj?.ToString() ?? "";
                        if (!string.IsNullOrWhiteSpace(imageUrl))
                        {
                            try
                            {
                                string fileName = Path.GetFileName(new Uri(imageUrl).LocalPath);
                                string filePath = Path.Combine(listingFolder, fileName);
                                
                                if (!File.Exists(filePath))
                                {
                                    byte[] imageBytes = await httpClient.GetByteArrayAsync(imageUrl);
                                    await File.WriteAllBytesAsync(filePath, imageBytes);
                                    Console.WriteLine($"Downloaded {fileName} for Listing {currentListingId}");
                                }
                            }
                            catch (Exception ex)
                            {
                                Console.WriteLine($"Error downloading {imageUrl}: {ex.Message}");
                            }
                        }
                    }
                }
                
                listingId++;
            }
            
            Console.WriteLine("Processing complete.");
        }
    }
}
