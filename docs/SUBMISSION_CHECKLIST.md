# Final submission checklist

Tick each item and keep the evidence handy. Points are from the rubric.

| Rubric item | Points | What proves it | Done |
| --- | --- | --- | --- |
| MVC project with responsive design | 50 | Models / Views / Controllers folders, Bootstrap + `site.css` breakpoints; shown in the screencast using the phone-size preview | [ ] |
| CRUD operations | 80 | See the CRUD map in the README. Demonstrate create, retrieve, update and delete on **books** and **reviews** | [ ] |
| Third-party web service | 20 | Open Library lookup on Add a book (`OpenLibraryService.cs`) | [ ] |
| Deployment | 50 | Public URL works from a phone or private window; demo login works | [ ] |
| GitHub | 50 | Repository link, README with overview and run instructions, clear folder layout, several commits | [ ] |
| Screencast | 50 | 5 to 10 minutes: code tour first, then live demo (see `SCREENCAST_SCRIPT.md`) | [ ] |

## Before you submit

1. [ ] Run the project locally. Click through the five-minute tour in the README. Fix anything that fails.
2. [ ] Push to GitHub. Open the repository in a private browser window to confirm it is public (or shared with your instructor).
3. [ ] Put the live URL and GitHub URL at the top of the README, commit and push.
4. [ ] Deploy (see `DEPLOYMENT.md`). Open the live site in a private window. Log in as the librarian and the member and repeat the CRUD steps there.
5. [ ] Test the live site on your phone.
6. [ ] Record and watch the screencast once. Check the audio and that the text is readable.
7. [ ] Make the zip: in File Explorer copy the project folder, **delete the `bin`, `obj` and `.vs` folders**, then right-click > Send to > Compressed (zipped) folder. (They are rebuilt automatically, and they make the zip huge.) The zip must still contain `BookNest.sln`, the `BookNest` folder, `README.md` and `docs`.
8. [ ] Submit: the zip, the live URL, the GitHub URL and the screencast.

## Be ready to explain
- Why business rules are in `LendingService` and not in the controllers.
- What the Serializable transaction prevents.
- How roles are enforced (`[Authorize(Roles = ...)]`) and why anti-forgery tokens matter.
- What happens when the Open Library API is unavailable.
