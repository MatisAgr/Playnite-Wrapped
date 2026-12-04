using System;
using System.Collections.Generic;
using Playnite.SDK;

namespace PlayniteWrapped
{
    public class WrappedSettings : ISettings
    {
        internal WrappedPlugin Plugin; // not serialized: non-public
        private WrappedSettings editing;

        public bool ExcludeHidden { get; set; } = true;
        public bool NotifyNewPeriod { get; set; } = true;
        public bool AutoAdvance { get; set; } = true;
        public DateTime? LastNotifiedWeek { get; set; }
        public DateTime? LastNotifiedMonth { get; set; }
        public DateTime? LastNotifiedYear { get; set; }
        /// <summary>Periods watched up to the summary (Period.ToString()); the picker shows their podium.</summary>
        public List<string> SeenPeriods { get; set; } = new List<string>();
        public bool HelpSeen { get; set; }

        public void BeginEdit() => editing = (WrappedSettings)MemberwiseClone();

        public void CancelEdit()
        {
            if (editing == null) return;
            ExcludeHidden = editing.ExcludeHidden;
            NotifyNewPeriod = editing.NotifyNewPeriod;
            AutoAdvance = editing.AutoAdvance;
        }

        public void EndEdit() => Plugin?.SavePluginSettings(this);

        public bool VerifySettings(out List<string> errors)
        {
            errors = new List<string>();
            return true;
        }
    }
}
