namespace HealthFiles
{
    /// <summary>
    /// Short, plain hover labels for the 3D office. Objects keep their (longer) displayLabel for state tracking;
    /// this resolver turns id + state into what the player actually sees in the hover pill.
    /// </summary>
    public static class InteractableLabels
    {
        public static string Get(InteractableObject io)
        {
            if (io == null) return string.Empty;
            string raw = io.displayLabel ?? string.Empty;
            string lower = raw.ToLowerInvariant();

            switch (io.interactableId)
            {
                case "desk_phone": return "Desk Phone";
                case "desk_computer": return "Computer";
                case "desk_pc_tower": return raw.StartsWith("PC Tower") ? raw : "PC Tower";
                case "pc_rear_lan":
                case "pc_rear_hdmi":
                case "pc_rear_crypto_usb":
                case "pc_rear_rogue_usb":
                case "pc_rear_audio":
                case "pc_rear_psu": return raw;
                case "cabinet_drawer_1": return lower.StartsWith("close") ? "Close Drawer B-01" : "Drawer B-01";
                case "cabinet_drawer_2": return lower.StartsWith("close") ? "Close Drawer B-02" : "Drawer B-02";
                case "cabinet_drawer_3": return lower.StartsWith("close") ? "Close Drawer B-03" : "Drawer B-03";
                case "cabinet_alex_letter": return "Envelope from A. Moretti";
                case "cabinet_archive_letter_2024": return "2024 Archive Envelope (G. Vale)";
                case "cabinet_letter_citizen_funny":
                case "cabinet_letter_citizen_detox": return "Letter";
                case "drawer_it_cheatcard": return "Marco's Note Card";
                case "drawer_espresso_pod": return "Pocket Coffee";
                case "drawer_prev_note": return "Folded Note";
                case "bookshelf_manual": return "Investigation Manual";
                case "book_easter_myths": return "Book: 101 Viral Health Myths";
                case "book_easter_privacy": return "Book: Digital Privacy 101";
                case "book_easter_coffee": return "Book: The Detective's Coffee Guide";
                case "printer_daniel": return lower.Contains("jam") ? "Printer (paper jam)" : "Printer";
                case "evidence_board": return "Evidence Board";
                case "desk_coffee": return lower.Contains("empty") ? "Empty Coffee Mug" : "Coffee Mug";
                case "office_water_cooler": return "Water Cooler";
                case "office_window": return "Window";
                case "desk_lamp": return "Desk Lamp";
                case "desk_trash_can": return "Trash Can";
                case "office_light_switch": return "Light Switch";
                case "desk_mail_log": return "Daily Brief";
                case "office_door": return "Office Door";
                case "tour_cabinet": return "Filing Cabinet";
                case "tour_bookshelf": return "Bookshelf";
                // Day 2-4 interactables
                case "sofia_phone": return "Sofia's phone";
                case "sofia_visitor": return "Sofia Romano";
                case "cafe_barista": return "Barista: order a coffee";
                case "cafe_pastry": return "Pastry case";
                case "cafe_paper": return "Today's paper";
                case "cafe_luca": return "Luca Ferri";
                case "cafe_marta": return "Marta Bianchi";
                case "printer_printout": return "Printout (ready)";
            }

            // Fallback: drop long bracketed hints, e.g. "Workstation PC Tower (Check Security Status)" -> "Workstation PC Tower"
            int paren = raw.IndexOf(" (");
            return paren > 0 ? raw.Substring(0, paren) : raw;
        }
    }
}
