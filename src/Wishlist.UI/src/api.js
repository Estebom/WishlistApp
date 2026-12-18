// Every call to the API goes through apiGet, so every request carries the signed-in user.

const baseUrl = import.meta.env.VITE_API_URL

/**
 * GETs a path from the API and returns the parsed JSON.
 * @param {string} path For example '/api/lists'.
 * @param {string | null} userId The signed-in user's ID, sent as the X-User-Id header. Null before anyone is chosen.
 */
export async function apiGet(path, userId) {
  const headers = {}
  if (userId) {
    headers['X-User-Id'] = userId
  }

  const response = await fetch(`${baseUrl}${path}`, { headers })
  if (!response.ok) {
    throw new Error(`${path} returned ${response.status} ${response.statusText}`)
  }
  return response.json()
}
