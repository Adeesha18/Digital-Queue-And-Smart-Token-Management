namespace DigitalQueue.Common.Constant;

public static class AppCostant
{
    public static class ApiRoutes
    {
        public const string Register = "api/auth/register";
        public const string Login = "api/auth/login";
        public const string MyCounters = "api/staff/me/counters";
        public const string ServiceCounters = "api/services/{serviceId}/counters";
        public const string CounterAvailability = "api/counters/{counterId}/availability";
        public const string Counters = "api/counters";
        public const string Counter = "api/counters/{counterId}";
        public const string CounterStatus = "api/counters/{counterId}/status";
        public const string Organization = "api/organization";
        public const string OrganizationSettings = "settings";
        public const string Permissions = "api/permissions/me";
        public const string Queue = "api/services/{serviceId}/queue";
        public const string Position = "api/tokens/{tokenId}/position";
        public const string CallNext = "api/counters/{counterId}/call-next";
        public const string Start = "api/tokens/{tokenId}/start";
        public const string Complete = "api/tokens/{tokenId}/complete";
        public const string Skip = "api/tokens/{tokenId}/skip";
        public const string DailyReport = "api/reports/daily";
        public const string Services = "api/services";
        public const string BookingWindow = "api/services/booking-window";
        public const string Performance = "api/services/performance";
        public const string Providers = "api/services/{serviceId}/providers";
        public const string Capacity = "api/services/capacity";
        public const string Service = "api/services/{serviceId}";
        public const string ServiceStatus = "api/services/{serviceId}/status";
        public const string Availability = "api/services/{serviceId}/availability";
        public const string Tokens = "api/tokens";
        public const string MyTokens = "api/tokens/me";
        public const string History = "api/tokens/{tokenId}/history";
        public const string Cancel = "api/tokens/{tokenId}/cancel";
        public const string Staff = "api/staff";
        public const string StaffStatus = "api/staff/{staffId}/status";
        public const string StaffCounters = "api/staff/{staffId}/counters";
        public const string Base = "/api";
        public const string QueueHub = "/hubs/queue";
        public const string DevelopmentOrigin = "http://localhost:3000";
        public const string SwaggerDocument = "v1/swagger.json";
    }

    public static class Messages
    {
        public const string AdminConfiguration = "Supply Admin:Name (up to 150 characters), a valid Admin:Email, and Admin:Password (10-128 characters) in appsettings.json.";
        public const string AdminCreated = "Administrator created.";
        public const string ProvisioningFailed = "Provisioning failed. Check SQL Server access, migrations and account uniqueness.";
        public const string JwtIdentityRequired = "Set Jwt:Issuer and Jwt:Audience in DigitalQueue/appsettings.json.";
        public const string JwtLifetimeInvalid = "Set Jwt:AccessTokenExpirationMinutes to a positive integer and Jwt:ClockSkewSeconds to a nonnegative integer.";
        public const string JwtSigningKeyInvalid = "Set Jwt:Key in appsettings.json to at least 32 random bytes encoded as Base64.";
        public const string LoginThrottled = "Too many login attempts. Try again later.";
        public const string LoginWindowInvalid = "LoginRateLimit:WindowSeconds must be between 1 and 3600.";
        public const string ConnectionRequired = "Supply ConnectionStrings:DigitalQueue in appsettings.json.";
        public const string InvalidOrganization = "Only Hospital is supported. Choose a valid time zone.";
        public const string InvalidWeek = "Supply distinct entries for all seven weekdays (Sunday 0 through Saturday 6).";
        public const string RequiredOpenDay = "Select at least one open working day.";
        public const string HolidayNameRequired = "Enter a name for every holiday (up to 100 characters).";
        public const string DuplicateHoliday = "Duplicate holiday date: {0:yyyy-MM-dd}.";
        public const string EmailRegistered = "Email already registered.";
        public const string AdminExists = "Administrator already provisioned.";
        public const string InvalidCredentials = "Invalid credentials.";
        public const string FinishCurrentTicket = "Complete the current ticket first.";
        public const string CounterHoursPair = "Supply both counter hours or neither.";
        public const string CounterBusy = "Counter busy.";
        public const string ActiveAppointments = "Counter has active appointments.";
        public const string ServiceInactive = "Service inactive.";
        public const string DateRequired = "Date required.";
        public const string CounterInactive = "Counter or service inactive.";
        public const string CounterClosed = "Counter offline, closed or on break.";
        public const string NoWaiting = "No waiting tokens.";
        public const string InvalidTransition = "Invalid token transition.";
        public const string SkipReasonRequired = "Skip reason required.";
        public const string OutsideBookingWindow = "Date outside the booking window.";
        public const string AccountUnavailable = "Account unavailable.";
        public const string OrganizationMissing = "Organization settings are not initialized. Apply migrations and seed starter data.";
        public const string NotFound = "Resource not found.";
        public const string Forbidden = "Access denied.";
        public const string InvalidPage = "Invalid page.";
        public const string InvalidHours = "Check opening and closing times.";
        public const string BreakNameRequired = "Name every break.";
        public const string InvalidBreaks = "Breaks must be within hours and cannot overlap.";
        public const string DurationRequired = "Service does not have a configured average duration.";
        public const string DisabledService = "This service is currently disabled.";
        public const string HolidayClosure = "Closed for {0} holiday.";
        public const string OrganizationClosed = "Organization is closed on {0}s.";
        public const string ServiceClosedOnDay = "{0} is closed on {1}s.";
        public const string CounterOutsideService = "Counter hours on {0} must be within service hours ({1:HH\\:mm}–{2:HH\\:mm}).";
        public const string CounterDurationConflict = "Counter hours must allow at least one service on {0}.";
        public const string OutstandingBookings = "Outstanding bookings prevent deactivation.";
        public const string InsufficientTime = "Not enough working time left today.";
        public const string CapacityReached = "Daily token limit reached for this date.";
        public const string ConfigureWorkingDays = "Configure organization working days before creating a service.";
        public const string RequiredWorkingDay = "Select at least one working day.";
        public const string InvalidWeekdays = "Use distinct weekdays (Sunday 0 through Saturday 6).";
        public const string MissingHours = "Supply hours for every open day.";
        public const string ClosedOrganizationDay = "Service cannot be open on {0} because the organization is closed.";
        public const string ServiceOutsideOrganization = "Service hours on {0} must be within organization hours ({1:HH\\:mm}–{2:HH\\:mm}).";
        public const string DurationConflict = "Each open day needs room for one full {0}-minute service.";
        public const string ScheduleConflict = "Schedule or limit conflicts with issued tokens.";
        public const string SettingsChanged = "Settings changed. Reload before saving.";
        public const string AppointmentConflict = "Hours conflict with an existing appointment.";
        public const string PrefixInUse = "Another service has already issued tickets with this prefix.";
        public const string ZoneConflict = "Time zone cannot be changed while active tickets exist.";
        public const string HolidayBookingCount = "{0} ({1:yyyy-MM-dd}): {2} active booking(s)";
        public const string HolidayConflict = "Holiday conflicts with existing bookings — {0}. Existing appointments were not changed.";
        public const string WeekdayBookingCount = "{0}: {1} active booking(s)";
        public const string WeekdayConflict = "Closing weekday(s) conflicts with existing bookings — {0}.";
        public const string BreakOutsideHours = "Cannot change {0} hours ({1:HH\\:mm}–{2:HH\\:mm}): {3} has a break outside this window.";
        public const string InsufficientServiceHours = "Cannot change {0} hours: {1} needs room for at least one {2}-minute service.";
        public const string CannotCloseDay = "Cannot close {0}: service '{1}' is scheduled open on that day.";
        public const string ServiceHoursConflict = "Cannot set {0} hours to {1:HH\\:mm}–{2:HH\\:mm}: service '{3}' operates {4:HH\\:mm}–{5:HH\\:mm}.";
        public const string CounterHoursConflict = "Cannot shrink {0} hours: counter '{1}' ({2}) operates {3:HH\\:mm}–{4:HH\\:mm}.";
        public const string CounterCapacityConflict = "Cannot shrink {0} hours: counter '{1}' ({2}) would have no room for a full service.";
        public const string AppointmentHoursConflict = "Cannot change {0} hours: {1} has an appointment on {2:yyyy-MM-dd} at {3:HH\\:mm}.";
        public const string ServicePaused = "Service paused or not yet open. Estimate includes scheduled breaks.";
        public const string NoCounterOnline = "No counter online. Estimate unavailable.";
        public const string InsufficientTimeToday = "Not enough working time left today. Please check with staff.";
        public const string ServiceClosed = "Service closed.";
        public const string NoCapacity = "No remaining capacity.";
        public const string DuplicateBooking = "Already booked.";
        public const string AppointmentPair = "Select both provider and time.";
        public const string ProviderUnavailable = "Provider unavailable.";
        public const string FutureSlotRequired = "Choose a future appointment time.";
        public const string CancellationReasonRequired = "A cancellation reason is required.";
        public const string CannotCancel = "Token cannot be cancelled.";
        public const string NotStaff = "Not a staff account.";
        public const string InvalidAssignments = "Choose active staff and counters.";
        public const string BusyAssignment = "Cannot withdraw staff from a busy counter.";
        public const string ConcurrentUpdate = "Duplicate or concurrent update. Refresh and try again.";
        public const string RequestLog = "Request {Trace} failed: {ErrorType}";
        public const string UnexpectedError = "Unexpected server error.";
        public const string RefreshDeferred = "Queue refresh deferred to polling: {Type}";
    }

    public static class ConfigKeys
    {
        public const string ConnectionName = "DigitalQueue";
        public const string Jwt = "Jwt";
        public const string AdminSection = "Admin";
        public const string Demo = "SeedDemo";
        public const string TimeZone = "FacilityTimeZone";
        public const string LoginWindow = "LoginRateLimit:WindowSeconds";
        public const string ProvisionAdmin = "--provision-admin";
        public const string FileName = "appsettings.json";
    }

    public static class ApiMetadata
    {
        public const string Version = "v1";
        public const string Title = "Digital Queue API";
        public const string SwaggerTitle = "Digital Queue API v1";
        public const string BearerScheme = "bearer";
        public const string TokenFormat = "JWT";
        public const string NoStore = "no-store";
        public const string TraceId = "traceId";
        public const string QueueChanged = "QueueChanged";
        public const string SubjectClaim = "sub";
        public const string RoleClaim = "role";
    }

    public static class AuditLabels
    {
        public const string SystemActor = "System";
        public const string UserActor = "User";
        public const string Organization = "Organization";
        public const string Counter = "Counter:{0}";
        public const string Service = "Service:{0}";
    }

    public static class Defaults
    {
        public const string Administrator = "Administrator";
        public const string OrganizationName = "General Hospital";
        public const string Lunch = "Lunch";
        public static IReadOnlyList<string> DefaultTimeZones { get; } =
        [
            "Asia/Kolkata",
            "UTC",
            "Asia/Dubai",
            "Asia/Singapore",
            "Asia/Tokyo",
            "Europe/London",
            "Europe/Berlin",
            "America/New_York",
            "America/Chicago",
            "America/Denver",
            "America/Los_Angeles",
            "Australia/Sydney"
        ];
        public const string Hospital = "Hospital";
        public static IReadOnlyList<(string Name, string Prefix, int Minutes, int Start, int End, int Counters)> HospitalServices { get; } =
        [
            ("General Consultation", "GEN", 15, 9, 17, 2),
            ("Dental Consultation", "DEN", 30, 10, 17, 1),
            ("Laboratory Services", "LAB", 10, 9, 16, 2),
            ("Pharmacy", "PHA", 5, 9, 18, 1),
            ("Billing and Payments", "BIL", 5, 9, 18, 1),
            ("Health Checkup", "HLT", 20, 9, 15, 1)
        ];
        public const int AdvanceDays = 15;
        public const int TokenDigits = 3;
        public const int OpeningHour = 9;
        public const int ClosingHour = 18;
        public const int ServiceClosingHour = 17;
        public const int LunchStartHour = 13;
        public const int LunchEndHour = 14;
        public const int DailyLimit = 30;
        public const int NotificationTimeoutSeconds = 3;
        public const string CounterName = "{0} Counter {1}";
    }

    public static class Patterns
    {
        public const string OrganizationPrefix = "[A-Za-z]{0,8}";
        public const string ServicePrefix = "[A-Za-z]{1,12}";
        public const string IssuedNumberSuffix = "[0-9]%";
        public const string ConflictSeparator = "; ";
        public const string PrefixSeparator = "-";
        public const string DecimalFormat = "D";
        public const string FallbackPrefix = "S{0}-";
    }

    public static class Policies
    {
        public const string ManageServices = nameof(ManageServices);
        public const string ManageCounters = nameof(ManageCounters);
        public const string ManageStaff = nameof(ManageStaff);
        public const string ReadReports = nameof(ReadReports);
        public const string ReadQueue = nameof(ReadQueue);
        public const string MoveTickets = nameof(MoveTickets);
        public const string BookTokens = nameof(BookTokens);
        public const string CancelTokens = nameof(CancelTokens);
        public const string Login = "login";
    }

    public static class Limits
    {
        public const int NameLength = 150;
        public const int EmailLength = 254;
        public const int MinPasswordLength = 10;
        public const int PasswordLength = 128;
        public const int PasswordHashLength = 512;
        public const int DescriptionLength = 500;
        public const int ReasonLength = 500;
        public const int HolidayNameLength = 100;
        public const int CounterNameLength = 100;
        public const int CategoryLength = 100;
        public const int PhoneLength = 32;
        public const int ServiceCodeLength = 32;
        public const int PrefixLength = 12;
        public const int EnumLength = 20;
        public const int ActorTypeLength = 10;
        public const int AdvanceDays = 365;
        public const int Holidays = 366;
        public const int TokenDigits = 8;
        public const int Breaks = 32;
        public const int BreakNameLength = 80;
        public const int PageSize = 50;
        public const int MaxPage = 40_000_000;
        public const int ConflictExamples = 3;
    }

    public static class CalendarRules
    {
        public const int DaysPerWeek = 7;
        public const int LastWeekday = 6;
        public const int MinutesPerHour = 60;
        public const int SecondsPerMinute = 60;
        public const int MinutesPerDay = 1440;
        public const int MinimumSamplesForActualAverage = 5;
        public const int HistorySize = 20;
        public static readonly TimeOnly LastMinute = new(23, 59);
    }

    public static class SecurityLimits
    {
        public const int MinSigningKeyBytes = 32;
        public const int AccountAttempts = 5;
        public const int IpAttempts = 30;
        public const int WindowSeconds = 60;
        public const int MaxWindowSeconds = 3600;
        public const int PartitionMask = 4095;
    }

    public static class DatabaseErrors
    {
        public const int DuplicateIndex = 2601;
        public const int DuplicateKey = 2627;
        public const int Deadlock = 1205;
    }

    public static class DatabaseSchema
    {
        public const string Counters = "Counters";
        public const string OrganizationWorkingDays = "OrganizationWorkingDays";
        public const string OrganizationWeekdayConstraint = "CK_OrganizationWorkingDay_Day";
        public const string WeekdayRule = "DayOfWeek <= 6";
        public const string OrganizationWorkingDayHoursConstraint = "CK_OrganizationWorkingDay_Hours";
        public const string OrganizationWorkingDayHoursRule = "Opens < Closes";
        public const string QueueHistory = "QueueHistory";
        public const string QueueHistoryActorConstraint = "CK_QueueHistory_Actor";
        public const string QueueHistoryActorRule = "(ActorType='System' AND ChangedByUserId IS NULL) OR (ActorType='User' AND ChangedByUserId IS NOT NULL)";
        public const string QueueHistoryStatesConstraint = "CK_QueueHistory_States";
        public const string QueueHistoryStatesRule = "OldStatus IN ('Booked','Waiting','Called','InService','Completed','Cancelled','Skipped') AND NewStatus IN ('Booked','Waiting','Called','InService','Completed','Cancelled','Skipped')";
        public const string QueueHistorySkipConstraint = "CK_QueueHistory_Skip";
        public const string QueueHistorySkipRule = "NewStatus <> 'Skipped' OR (Reason IS NOT NULL AND LEN(Reason)>0)";
        public const string Services = "Services";
        public const string ServiceLimitConstraint = "CK_Service_Limit";
        public const string ServiceLimitRule = "DailyTokenLimit > 0";
        public const string ServiceDurationConstraint = "CK_Service_Duration";
        public const string ServiceDurationRule = "EstimatedDurationMinutes > 0";
        public const string ServiceSchedule = "ServiceSchedule";
        public const string ServiceScheduleDayConstraint = "CK_ServiceSchedule_Day";
        public const string StaffCounterAssignments = "StaffCounterAssignments";
        public const string Tokens = "Tokens";
        public const string TokenNumberConstraint = "CK_Token_Number";
        public const string TokenNumberRule = "TokenNumber > 0";
        public const string TokenActiveConstraint = "CK_Token_Active";
        public const string TokenActiveRule = "(IsActiveBooking=1 AND Status IN ('Booked','Waiting','Called','InService')) OR (IsActiveBooking=0 AND Status IN ('Completed','Cancelled','Skipped'))";
        public const string TokenBusyConstraint = "CK_Token_Busy";
        public const string TokenBusyRule = "(OccupiesCounter=1 AND Status IN ('Called','InService') AND CounterId IS NOT NULL) OR (OccupiesCounter=0 AND Status NOT IN ('Called','InService'))";
        public const string TokenTimesConstraint = "CK_Token_Times";
        public const string TokenTimesRule = "CalledAtUtc >= IssuedAtUtc AND StartedAtUtc >= CalledAtUtc AND CompletedAtUtc >= StartedAtUtc";
        public const string ReservedSlotFilter = "[ProviderId] IS NOT NULL AND [IsActiveBooking] = 1";
        public const string ActiveBookingFilter = "[IsActiveBooking] = 1";
        public const string OccupiedCounterFilter = "[OccupiesCounter] = 1";
        public const string TokenSequence = "TokenSequence";
        public const string TokenSequenceConstraint = "CK_TokenSequence_Sequence";
        public const string TokenSequenceRule = "LastTokenNumber >= 0";
        public const string Users = "Users";
        public const string UserRoleConstraint = "CK_User_Role";
        public const string UserRoleRule = "Role IN ('Customer','Staff','Admin')";
    }
}
