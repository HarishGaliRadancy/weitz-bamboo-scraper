using Microsoft.Extensions.Configuration;
using OpenQA.Selenium;
using OpenQA.Selenium.Chrome;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Xml.Linq;

namespace WeitzBambooScraper
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var config = new ConfigurationBuilder()
                .AddJsonFile("appsettings.json")
                .Build();

            string logPath = config["LoggingPath"];
            string xmlOutputPath = config["ScrapePath"];

            Logger.Log("Start scraping: " + DateTime.Now);

            List<Job> jobList = new List<Job>();
            List<string> jobLinks = new List<string>();

            var chromeOptions = new ChromeOptions();
            chromeOptions.AddArgument("--headless");
            chromeOptions.AddArgument("--no-sandbox");
            chromeOptions.AddArgument("--disable-dev-shm-usage");
            chromeOptions.AddArgument("--disable-gpu");

            try
            {
                using (IWebDriver driver = new ChromeDriver(chromeOptions))
                {
                    driver.Manage().Window.Maximize();
                    driver.Manage().Timeouts().ImplicitWait = TimeSpan.FromSeconds(6);

                    driver.Navigate().GoToUrl("https://theweitzcompany.bamboohr.com/careers");
                    Thread.Sleep(5000);

                    var jobElements = driver.FindElements(By.XPath("//a[contains(@href, '/careers/')]"));

                    foreach (var job in jobElements)
                    {
                        string href = job.GetAttribute("href");
                        if (!string.IsNullOrEmpty(href) && !jobLinks.Contains(href))
                        {
                            jobLinks.Add(href);
                        }
                    }

                    Logger.Log($"Found total jobs: {jobLinks.Count}");

                    var selectedJobs = jobLinks.Take(5).ToList();

                    foreach (var jobUrl in selectedJobs)
                    {
                        try
                        {
                            driver.Navigate().GoToUrl(jobUrl);
                            Thread.Sleep(1000);

                            Job job = new Job
                            {
                                JobID = jobUrl.Split('/').Last(),
                                Applyurl = jobUrl,
                                JobUrl = jobUrl
                            };

                            try
                            {
                                job.JobTitle = driver.FindElement(By.CssSelector("h3.jss-g20")).Text;
                            }
                            catch { job.JobTitle = ""; }

                            try
                            {
                                string location = driver.FindElement(By.CssSelector("span.jss-g21")).Text;
                                if (!string.IsNullOrWhiteSpace(location))
                                {
                                    if (location.Contains('-'))
                                    {
                                        job.Category = location.Split('-')[0].Trim();
                                        job.Locations = location.Split('-')[1].Trim();
                                    }
                                    else
                                    {
                                        job.Locations = location;
                                    }
                                }
                            }
                            catch { job.Locations = ""; }

                            try
                            {
                                job.EmploymentType = driver.FindElement(By.CssSelector("p.jss-g46.jss-g52")).Text;
                            }
                            catch { job.EmploymentType = ""; }

                            try
                            {
                                job.Experience = driver.FindElement(By.CssSelector("p.jss-g46.jss-g54")).Text;
                            }
                            catch { job.Experience = ""; }

                            try
                            {
                                var descElement = driver.FindElement(By.CssSelector("div.BambooRichText.jss-g29"));
                                job.JobDescription = descElement.GetAttribute("innerHTML");
                            }
                            catch { job.JobDescription = ""; }

                            jobList.Add(job);
                            Logger.Log($"Scraped job: {job.JobID} - {job.JobTitle}");
                        }
                        catch (Exception ex)
                        {
                            Logger.Error($"Error scraping job at {jobUrl}: {ex.Message}");
                        }
                    }
                }

                int totalJobs = jobLinks.Count;
                int scraped = jobList.Count;
                decimal variance = totalJobs == 0 ? 0 : (decimal)scraped / totalJobs * 100;

                Logger.Log($"Scraping Variance: {variance}%");

                if (variance > 90 || scraped >= 5)
                {
                    var outputDir = Path.GetDirectoryName(xmlOutputPath);
                    if (!string.IsNullOrEmpty(outputDir) && !Directory.Exists(outputDir))
                    {
                        Directory.CreateDirectory(outputDir);
                        Logger.Log($"Created missing output directory: {outputDir}");
                    }

                    XDocument xmlDoc = new XDocument(new XElement("Jobs"));

                    foreach (var job in jobList)
                    {
                        var jobElement = new XElement("Job",
                            new XElement("JobID", job.JobID),
                            new XElement("Title", job.JobTitle),
                            new XElement("Description", job.JobDescription),
                            new XElement("Category", job.Category),
                            new XElement("Locations", job.Locations),
                            new XElement("Applyurl", job.Applyurl),
                            new XElement("JobUrl", job.JobUrl),
                            new XElement("EmploymentType", job.EmploymentType),
                            new XElement("Experience", job.Experience)
                        );

                        xmlDoc.Root.Add(jobElement);
                    }

                    xmlDoc.Save(xmlOutputPath);
                    Logger.Log("XML saved to: " + xmlOutputPath);
                    Logger.Log("Scraping completed at: " + DateTime.Now);
                }
                else
                {
                    Logger.Log("Variance too low; XML not saved.");
              
                }
            }
            catch (Exception ex)
            {
                Logger.Error("Fatal error during scraping: " + ex.Message);
            }

            // Wait to keep the app running so container doesn't exit immediately
            //Console.WriteLine("Scraping done. Press Enter to exit...");
            //Console.ReadLine();
        }
    }
}
