window.convertToLocalTimezone = () => {
    const elements = document.querySelectorAll('.local-datetime');
    
    elements.forEach(element => {
        const utcDateString = element.getAttribute('data-utc');
        if (utcDateString) {
            try {
                const utcDate = new Date(utcDateString);
                
                // Format to local timezone with same format: "MMM dd, yyyy HH:mm"
                const localDateString = utcDate.toLocaleString('en-US', {
                    month: 'short',
                    day: '2-digit',
                    year: 'numeric',
                    hour: '2-digit',
                    minute: '2-digit',
                    hour12: false
                });
                
                element.textContent = localDateString;
            } catch (error) {
                console.warn('Failed to convert datetime:', utcDateString, error);
            }
        }
    });
};