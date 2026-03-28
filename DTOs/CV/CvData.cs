using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace api.DTOs.CV
{
    public class CvData
    {
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Phone { get; set; } = string.Empty;
        public string Address { get; set; } = string.Empty;
        public string DateOfBirth { get; set; } = string.Empty;
        public string Summary { get; set; } = string.Empty;
        public List<CvEducation> Educations { get; set; } = new();
        public List<CvExperience> Experiences { get; set; } = new();
        public List<string> Skills { get; set; } = new();
        public List<CvProject> Projects { get; set; } = new();
        public List<CvCertificate> Certificates { get; set; } = new();
        public List<string> Languages { get; set; } = new();
            public string Position { get; set; } = string.Empty;           
    public string CareerGoal { get; set; } = string.Empty;
     public List<CvAward> Awards { get; set; } = new();           
    public List<CvActivity> Activities { get; set; } = new();
    }
}