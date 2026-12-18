import { useEffect, useState } from "react";
import { apiGet } from "../api.js";

const visibilityNames = { 0: "Private", 1: "Public", 2: "Shared with groups" };

export default function Wishlists({ userId, users }) {  // props from the parent (App): who is signed in, and all users
  const [lists, setLists] = useState([]);               // state: data that changes
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState(null);

  useEffect(() => {                                     // runs after render
    let ignore = false;                                 // becomes true once this request is out of date

    // Showing "Loading..." right away on every user switch is intended, so this lint rule is off for these two lines.
    // oxlint-disable-next-line react/set-state-in-effect
    setLoading(true);
    // oxlint-disable-next-line react/set-state-in-effect
    setError(null);

    apiGet("/api/lists", userId)                        // sends X-User-Id: tells the API who is asking
      .then(data => { if (!ignore) setLists(data); })
      .catch(e => { if (!ignore) setError(e.message); })
      .finally(() => { if (!ignore) setLoading(false); });

    return () => { ignore = true; };                    // cleanup: runs before the effect runs again (user switched)
  }, [userId]);                                         // run again when the user changes

  const ownerName = ownerUserId => users.find(u => u.userId === ownerUserId)?.displayName ?? "Unknown";

  if (loading) return <p>Loading...</p>;
  if (error) return <p className="text-danger">Error: {error}</p>;

  return (
    <table className="table table-striped">
      <thead>
        <tr><th>List</th><th>Owner</th><th>Visible to</th></tr>
      </thead>
      <tbody>
        {lists.map(l => (
          <tr key={l.listId}>
            <td>{l.listName}</td>
            <td>{ownerName(l.ownerUserId)}</td>
            <td><span className="badge bg-secondary">{visibilityNames[l.visibility]}</span></td>
          </tr>
        ))}
      </tbody>
    </table>
  );
}
