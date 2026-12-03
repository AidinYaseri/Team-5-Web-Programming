// Returns the visitor's IANA time zone (for example "America/Toronto") so the server can read
// the booking form's date and time in the visitor's zone instead of its own.
window.animalClient = window.animalClient || {};
window.animalClient.getTimeZone = function () {
    try {
        return Intl.DateTimeFormat().resolvedOptions().timeZone || null;
    } catch {
        return null;
    }
};
