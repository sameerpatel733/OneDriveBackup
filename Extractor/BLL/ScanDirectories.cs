using System;
using System.Collections.Generic;
using System.Text;
using System.Xml.Linq;
using FileBackupServer.DAL;
using System.IO;
using Serilog;
using FileBackupServer.Interface;

namespace FileBackupServer.BLL
{

    internal class ScanDirectories : IScanDirectories
    {
        private readonly IDirectoriesRepository _drepo;

        public ScanDirectories(IDirectoriesRepository drepo)
        {
            _drepo = drepo;
        }
        public async Task ScanDirectoryById(int directoryId)
        {
           
        }
    }

}
