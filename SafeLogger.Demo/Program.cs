using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using SafeLogger;

namespace SafeLogger.Demo
{
    internal class Program
    {
        static void Main(string[] args)
        {
            var logger = new SafeLogger("app.log");
            logger.LogUserMessage("Application started.");
            Console.WriteLine("Log entry created.");
        }
    }
}
