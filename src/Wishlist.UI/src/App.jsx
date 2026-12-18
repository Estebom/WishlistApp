import { useEffect, useState } from 'react'
import { apiGet } from './api.js'
import Wishlists from './components/Wishlists.jsx'

// fetch throws a TypeError (no status code) when the browser blocks the response, for example because of CORS.
function describeError(error) {
  return error instanceof TypeError
    ? 'Could not read the response from the API. Is it running? If it is, open the browser console: it is probably CORS.'
    : error.message
}

export default function App() {
  const [users, setUsers] = useState([])
  const [userId, setUserId] = useState('')
  const [error, setError] = useState(null)

  // Fill the dropdown. No user is chosen yet, so this request has no X-User-Id header.
  useEffect(() => {
    let ignore = false
    apiGet('/api/users', null)
      .then((data) => { if (!ignore) setUsers(data) })
      .catch((e) => { if (!ignore) setError(describeError(e)) })
    return () => { ignore = true }
  }, [])

  return (
    <>
      <nav className="navbar bg-body-tertiary border-bottom">
        <div className="container">
          <span className="navbar-brand">Wishlist</span>
          <div className="d-flex align-items-center gap-2">
            <label htmlFor="signed-in-as" className="form-label mb-0 text-nowrap">Signed in as</label>
            <select
              id="signed-in-as"
              className="form-select"
              value={userId}
              onChange={(e) => setUserId(e.target.value)}
            >
              <option value="">Choose a user…</option>
              {users.map((u) => (
                <option key={u.userId} value={u.userId}>{u.displayName}</option>
              ))}
            </select>
          </div>
        </div>
      </nav>

      <main className="container py-4">
        {error && <div className="alert alert-danger">{error}</div>}

        {!userId && <p className="text-body-secondary">Choose a user to see their lists.</p>}

        {userId && (
          <>
            <h1 className="h4">My lists</h1>
            <Wishlists userId={userId} users={users} />
          </>
        )}
      </main>
    </>
  )
}
