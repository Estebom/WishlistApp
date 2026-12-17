1. 
- I asked for example table data.
- The model did not include a group owner as a group memeber. 
- I caught it in the output it gave me where the group members did not align.
- I added a new rule that better defines what a group memeber is.

2. 
- I asked for the repository interfaces to be implemented.
- The model added in extra methods not asked for and directly went to coding before showing me the planned code.
- I caught it when reviewing the code.
- I added a mention in CLAUDE.md to refer to the instructions every code request.

3. I asked for the services to utilize the repositories and for it to add a method to give list access to select groups.
- In the method the model utilized a non standard method directly calling the join table from the context.
- I caught this by going through the diff.
- I added a mention in CLAUDE.md correcting this behavior and to use the common developer standards to improve developer maintanability. 