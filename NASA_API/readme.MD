##Architecture Reality Check
<p>The foundation 2 style does not fit as well. Upon working with Foundation 3, I'm starting to see that a lot of application building,
especially when dealing with user input, is about catching errors; this goes doubly if working with data that can have field and input 
errors. Scalability has not been applied as of yet to the project, but I switched datasets because I wanted to use a better-working API.
When talking about call-and-response times for APIs, the architecture depends on that. For example, if a company works with a 3rd party 
vendor that provides data but their API is unreliable, architecture matters a lot until it doesn't. It matters because whatever software 
the company is using to query the 3rd party vendor's API needs to be able to retry often, but if the vendor's API never responds, there is
little reason for this architecture to even exist.
	Still, in the grand scheme of architecture and responsibility, an application -- especially one that needs to gather data from a reliable 
or semi-reliable API -- needs to be able to retry and catch/handle errors as well as log errors. Otherwise, how will anyone be able to fix 
what's going on with the application if it crashes, breaks, etc.? That was why I added two logs: one that handles user input and one that
handles actual application errors. I think they should be separate because looking through a large report and parsing throung unneeded
information is a waste of time.</p>

##Distributed Considerations
<p>My current pipeline is monolithic because I don't believe it is big enough or requires enough scalability to be distributed yet. Now, if 
it became obvious that this application was going to become bigger and multiple datasets would be added or users needed to add multiple 
different things to datasets or some other use-case scenario, then it would be worth it to distribute the console app into different scripts.
	I am using asynchronous communication, and I have not had any coordination challenges yet in this foundation exercise.
	NASA owns the data, but this is a scenario where NASA is employing the company I am writing this application for to manipulate the data
and simulate what extreme weather conditions humans could survive on Mars for long periods of time (decades), then the truth lives at the
first ingestion of data and every ingestion update of original NASA data. I would likely, if I was really writing this for a company, pair
off the data with the API link and a date with both a copy of code and an Excel spreadsheet in a PowerBI database for safekeeping and record.
</p>

##Risk Identification
<p>I think the biggest risk here is the architecture. If the architecture is not designed to handle all use-case errors, it could lead to a
lot of use-case errors. Also, the monolithic pipeline could lead to a lot of use-case errors if the application grows and becomes more complex.</p>