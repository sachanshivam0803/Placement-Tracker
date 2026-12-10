export interface Opening {
  id: number;
  companyName: string;
  jobTitle: string;
  description: string;
  eligibleBranch: string;
  minCgpa: number;
  maxBacklogs: number;
  graduationYear: number;
  deadline: string;
  isClosed: boolean;
  postedOn: string;
  applicantCount: number;
  hasDocument: boolean;
  documentFileName: string | null;
}

export interface Eligibility {
  eligible: boolean;
  reasons: string[];
}

export type ApplicationStatus = 'Applied' | 'Shortlisted' | 'Interview' | 'Selected' | 'Rejected';

export type OfferStatus = 'Pending' | 'Accepted' | 'Declined';

export interface Offer {
  id: number;
  applicationId: number;
  companyName: string;
  jobTitle: string;
  package: number;
  role: string;
  location: string;
  joiningDate: string;
  responseDeadline: string;
  status: OfferStatus;
  respondedOn: string | null;
  hasLetter: boolean;
  letterFileName: string | null;
  createdOn: string;
}

export interface SaveOffer {
  package: number;
  role: string;
  location: string;
  joiningDate: string;
  responseDeadline: string;
}

export type AnnouncementPriority = 'Normal' | 'High';

export interface Announcement {
  id: number;
  title: string;
  body: string;
  priority: AnnouncementPriority;
  targetBranch: string | null;
  targetBatch: number | null;
  expiresOn: string | null;
  createdOn: string;
  isExpired: boolean;
}

export interface SaveAnnouncement {
  title: string;
  body: string;
  priority: AnnouncementPriority;
  targetBranch: string;
  targetBatch: number | null;
  expiresOn: string | null;
}

export interface Interview {
  id: number;
  applicationId: number;
  roundName: string;
  scheduledAt: string;
  mode: string;
  venueOrLink: string | null;
  notes: string | null;
}

export interface CreateInterview {
  roundName: string;
  scheduledAt: string;
  mode: string;
  venueOrLink: string;
  notes: string;
}

export interface MyApplication {
  id: number;
  openingId: number;
  companyName: string;
  jobTitle: string;
  status: ApplicationStatus;
  appliedOn: string;
  timeline: StatusStep[];
  interviews: Interview[];
  offer: Offer | null;
}

export interface StatusStep {
  status: ApplicationStatus;
  changedOn: string;
}

export interface Applicant {
  applicationId: number;
  studentId: number;
  studentName: string;
  email: string;
  branch: string | null;
  cgpa: number | null;
  backlogCount: number | null;
  graduationYear: number | null;
  hasResume: boolean;
  status: ApplicationStatus;
  appliedOn: string;
  interviews: Interview[];
  offer: Offer | null;
}

export interface CreateOpening {
  companyName: string;
  jobTitle: string;
  description: string;
  eligibleBranch: string;
  minCgpa: number;
  maxBacklogs: number;
  graduationYear: number;
  deadline: string;
}

export interface UpdateOpening extends CreateOpening {
  isClosed: boolean;
}

export interface StudentProfile {
  id: number;
  fullName: string;
  email: string;
  branch: string | null;
  cgpa: number | null;
  backlogCount: number | null;
  graduationYear: number | null;
  hasResume: boolean;
}

export interface UpdateProfileData {
  fullName: string;
  branch: string;
  cgpa: number;
  backlogCount: number;
  graduationYear: number;
}

export interface BranchOfferStat {
  branch: string;
  count: number;
}

export interface Dashboard {
  openings: number;
  students: number;
  applications: number;
  applied: number;
  shortlisted: number;
  interview: number;
  selected: number;
  rejected: number;
  offersByBranch: BranchOfferStat[];
}

// One message in the notification bell
export interface Notification {
  id: number;
  message: string;
  link: string | null;
  isRead: boolean;
  createdOn: string;
}

export interface FunnelStage {
  stage: string;
  count: number;
}

export interface CompanyOfferStat {
  company: string;
  count: number;
}

export interface WeekApplicationStat {
  weekStart: string;
  count: number;
}

export interface Analytics {
  totalStudents: number;
  totalOpenings: number;
  totalApplications: number;
  selectedStudents: number;
  placementRate: number;
  pendingOffers: number;
  acceptedOffers: number;
  declinedOffers: number;
  funnel: FunnelStage[];
  offersByBranch: BranchOfferStat[];
  offersByCompany: CompanyOfferStat[];
  applicationsPerWeek: WeekApplicationStat[];
}

// One student row on the admin students page
export interface StudentRow {
  id: number;
  fullName: string;
  email: string;
  branch: string | null;
  cgpa: number | null;
  backlogCount: number | null;
  graduationYear: number | null;
  hasResume: boolean;
}

// Result of a CSV import
export interface ImportResult {
  created: number;
  skipped: number;
  errors: ImportRowError[];
}

export interface ImportRowError {
  row: number;
  message: string;
}
